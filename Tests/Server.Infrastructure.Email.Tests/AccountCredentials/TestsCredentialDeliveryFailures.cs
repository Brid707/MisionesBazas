using System.IO;
using System.Linq;
using System.Reflection;
using System;
using Application.Models;
using Application.Ports;
using Application.UseCases;
using Infrastructure.Email;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Server.Infrastructure.Email.Tests
{
    [TestFixture]
    public sealed class TestsCredentialDeliveryFailures
    {
        [TestCase(System.Net.Mail.SmtpStatusCode.GeneralFailure)]
        [TestCase(System.Net.Mail.SmtpStatusCode.MailboxUnavailable)]
        [TestCase(System.Net.Mail.SmtpStatusCode.ClientNotPermitted)]
        public void SmtpFailure_WorkerContinues_WithoutLoggingSensitiveData(System.Net.Mail.SmtpStatusCode status)
        {
            var logger = Substitute.For<ILoggerService>();
            int attempts = 0;
            Action<TransactionalEmailMessage> submit = message =>
                FailFirstSubmission(ref attempts, status);
            SmtpTransactionalEmailSender sender = CreateSender(logger, submit);
            Assert.That(sender.TryEnqueue(CreateMessage(false)), Is.True);
            Assert.That(sender.TryEnqueue(CreateMessage(false)), Is.True);
            sender.Dispose();
            Assert.That(WaitForWorker(sender), Is.True);
            Assert.That(attempts, Is.EqualTo(2), "A failed email must not stop subsequent submissions.");
            Assert.That(logger.ReceivedCalls().Count(), Is.EqualTo(2));
            string diagnostic = string.Join(" ", logger.ReceivedCalls().SelectMany(call => call.GetArguments())
                .Select(argument => argument?.ToString()));
            Assert.That(diagnostic, Does.Not.Contain("sensitive@example.com"));
            Assert.That(diagnostic, Does.Not.Contain("123456"));
        }

        [Test]
        public void SuppressedRequest_UsesQueue_WithoutSubmittingEmail()
        {
            int submissions = 0;
            SmtpTransactionalEmailSender sender = CreateSender(Substitute.For<ILoggerService>(),
                _ => System.Threading.Interlocked.Increment(ref submissions));
            Assert.That(sender.TryEnqueue(CreateMessage(true)), Is.True);
            sender.Dispose();
            Assert.That(WaitForWorker(sender), Is.True);
            Assert.That(submissions, Is.Zero);
        }

        private static void FailFirstSubmission(ref int attempts, System.Net.Mail.SmtpStatusCode status)
        {
            if (++attempts == 1)
            {
                throw new System.Net.Mail.SmtpException(status, "sensitive@example.com 123456");
            }
        }

        private static TransactionalEmailMessage CreateMessage(bool suppressDelivery)
        {
            return new TransactionalEmailMessage
            {
                SuppressDelivery = suppressDelivery,
                RecipientAddress = "sensitive@example.com",
                VerificationCode = "123456",
                EmailCultureName = "en-US"
            };
        }

        private static SmtpTransactionalEmailSender CreateSender(ILoggerService logger,
            Action<TransactionalEmailMessage> submit)
        {
            var options = new SmtpDeliveryOptions();
            foreach (string property in new[] { "Username", "SenderAddress", "ApplicationPassword" })
            {
                typeof(SmtpDeliveryOptions).GetProperty(property).SetValue(options, "fixture", null);
            }
            return (SmtpTransactionalEmailSender)Activator.CreateInstance(typeof(SmtpTransactionalEmailSender),
                BindingFlags.Instance | BindingFlags.NonPublic, null, new object[] { options, logger, submit }, null);
        }

        private static bool WaitForWorker(SmtpTransactionalEmailSender sender)
        {
            var worker = (System.Threading.Tasks.Task)typeof(SmtpTransactionalEmailSender)
                .GetField("_worker", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(sender);
            return worker.Wait(5000);
        }
    }
}
