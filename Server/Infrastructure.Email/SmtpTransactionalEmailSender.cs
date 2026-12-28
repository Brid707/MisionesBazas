using System;
using System.Collections.Concurrent;
using System.Net;
using System.Net.Mail;
using System.Threading.Tasks;
using Application.Models;
using Application.Ports;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Infrastructure.Email
{
    /// <summary>Bounds SMTP work on a dedicated worker; STARTTLS and local credentials are mandatory.</summary>
    public sealed class SmtpTransactionalEmailSender : ITransactionalEmailSender, IDisposable
    {
        private const int MaximumQueuedEmails = 32;
        private const int GmailSubmissionPort = 587;
        private const string GmailSubmissionHost = "smtp.gmail.com";
        private const int SmtpTimeoutMilliseconds = 5000;

        private readonly BlockingCollection<TransactionalEmailMessage> _messages =
            new BlockingCollection<TransactionalEmailMessage>(MaximumQueuedEmails);
        private readonly SmtpDeliveryOptions _options;
        private readonly ILoggerService _logger;
        private readonly Task _worker;
        private readonly Action<TransactionalEmailMessage> _submitMessage;
        private readonly object _lifecycleLock = new object();
        private bool _isDisposed;

        public SmtpTransactionalEmailSender(SmtpDeliveryOptions options, ILoggerService logger)
        {
            _submitMessage = SubmitToSmtp;
            _options = options;
            _logger = logger;
            _worker = Task.Factory.StartNew(ProcessQueue, TaskCreationOptions.LongRunning);
        }

        internal SmtpTransactionalEmailSender(SmtpDeliveryOptions options, ILoggerService logger,
            Action<TransactionalEmailMessage> submitMessage)
        {
            _submitMessage = submitMessage ?? SubmitToSmtp;
            _options = options;
            _logger = logger;
            _worker = Task.Factory.StartNew(ProcessQueue, TaskCreationOptions.LongRunning);
        }

        public bool IsConfigured => _options.IsConfigured;

        public bool HasEnqueued(TransactionalEmailMessage message)
        {
            bool isAccepted = false;
            lock (_lifecycleLock)
            {
                if (IsConfigured && !_isDisposed && message != null)
                {
                    isAccepted = _messages.TryAdd(
                        new TransactionalEmailMessage
                        {
                            RecipientAddress = message.RecipientAddress,
                            EmailCultureName = message.EmailCultureName,
                            Purpose = message.Purpose,
                            VerificationCode = message.VerificationCode,
                            ShouldSuppressDelivery = message.ShouldSuppressDelivery
                        });
                }
            }

            if (!isAccepted)
            {
                _logger.Warning("Transactional email job was not accepted by the bounded sender.");
            }

            return isAccepted;
        }

        private void ProcessQueue()
        {
            foreach (TransactionalEmailMessage message in _messages.GetConsumingEnumerable())
            {
                // All requests share admission; ineligible recipients never reach SMTP.
                if (!message.ShouldSuppressDelivery)
                {
                    SendMessage(message);
                }
            }
        }

        private void SendMessage(TransactionalEmailMessage message)
        {
            try
            {
                _submitMessage(message);
                _logger.Information("Transactional email accepted by SMTP; inbox delivery is not confirmed.");
            }
            catch (SmtpException ex)
            {
                // SMTP exception text may contain recipient addresses or provider response data.
                _logger.Warning("Transactional SMTP submission failed or is uncertain with status {SmtpStatus}.",
                    ex.StatusCode);
            }
            catch (FormatException)
            {
                _logger.Warning("Transactional email configuration has an invalid address.");
            }
            catch (InvalidOperationException)
            {
                _logger.Warning("Transactional email submission is unavailable.");
            }
        }

        private void SubmitToSmtp(TransactionalEmailMessage message)
        {
            using (MailMessage email = TransactionalEmailComposer.Compose(message, _options.SenderAddress))
            using (var smtp = new SmtpClient(GmailSubmissionHost, GmailSubmissionPort))
            {
                smtp.UseDefaultCredentials = false;
                smtp.Credentials = new NetworkCredential(_options.Username, _options.ApplicationPassword);
                smtp.EnableSsl = true;
                smtp.Timeout = SmtpTimeoutMilliseconds;
                smtp.Send(email);
            }
        }

        public void Dispose()
        {
            lock (_lifecycleLock)
            {
                if (!_isDisposed)
                {
                    _isDisposed = true;
                    _messages.CompleteAdding();
                }
            }
        }
    }
}
