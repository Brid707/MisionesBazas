using System;
using System.Configuration;
using System.Security;
using System.Security.Cryptography;
using System.ServiceModel;
using System.Threading;
using System.Threading.Tasks;
using Model.GameServices;
using Model.Security;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Model.Services
{
    /// <summary>Runs one bounded login attempt at a time and publishes results outside the WCF callback.</summary>
    public sealed class AuthenticationClient : IAuthenticationClient
    {
        private const string LoginFailureTemplate =
            "Login attempt failed. Failure={Failure}; ExceptionType={ExceptionType}.";
        private const string ChannelConfigurationFailureMessage = "The login channel configuration is invalid.";
        private readonly object _attemptGate = new object();
        private readonly ILoggerService _logger;
        private readonly Func<IUserLoginCallback, ILoginRequestChannel> _createChannel;
        private readonly Func<TimeSpan, CancellationToken, Task> _delayAsync;
        private LoginAttemptCallback _activeAttempt;
        private volatile bool _isDisposed;

        public AuthenticationClient(ILoggerService logger)
            : this(logger, callback => new LoginRequestChannel(callback), Task.Delay)
        {
        }

        internal AuthenticationClient(ILoggerService logger,
            Func<IUserLoginCallback, ILoginRequestChannel> createChannel,
            Func<TimeSpan, CancellationToken, Task> delayAsync)
        {
            _logger = logger;
            _createChannel = createChannel;
            _delayAsync = delayAsync;
        }

        public event EventHandler<LoginCompletedEventArgs> LoginCompleted;

        public event EventHandler<ConnectionErrorEventArgs> ConnectionErrorOccurred;

        /// <summary>Awaits one callback or a bounded failure; no request is automatically resent.</summary>
        public async Task<bool> IsLoginAnsweredAsync(string email, string plainPassword)
        {
            LoginAttemptCallback attempt = ReserveAttempt();
            bool hasResponse = false;
            if (attempt != null)
            {
                LoginCompletedEventArgs result;
                try
                {
                    result = await Task.Run(() => RunAttemptAsync(attempt, email, plainPassword));
                }
                finally
                {
                    lock (_attemptGate)
                    {
                        _activeAttempt = null;
                    }
                }
                if (!_isDisposed && !attempt.IsCanceled)
                {
                    hasResponse = HasPublishedResponse(result, attempt.Failure);
                }
            }
            return hasResponse;
        }

        public void Dispose()
        {
            LoginAttemptCallback attempt;
            lock (_attemptGate)
            {
                _isDisposed = true;
                attempt = _activeAttempt;
            }
            attempt?.Cancel();
        }

        private bool HasPublishedResponse(LoginCompletedEventArgs result, AuthenticationErrorType? failure)
        {
            bool hasResponse = false;
            if (result != null)
            {
                hasResponse = true;
                LoginCompleted?.Invoke(this, result);
            }
            else if (failure.HasValue)
            {
                ConnectionErrorOccurred?.Invoke(this, new ConnectionErrorEventArgs(failure.Value));
            }
            return hasResponse;
        }

        private LoginAttemptCallback ReserveAttempt()
        {
            LoginAttemptCallback attempt = null;
            lock (_attemptGate)
            {
                if (!_isDisposed && _activeAttempt == null)
                {
                    attempt = new LoginAttemptCallback(_logger);
                    _activeAttempt = attempt;
                }
            }
            return attempt;
        }

        private async Task<LoginCompletedEventArgs> RunAttemptAsync(LoginAttemptCallback attempt, string email,
            string plainPassword)
        {
            try
            {
                string passwordHash = PasswordHasher.ComputeSha256Hash(plainPassword);
                ILoginRequestChannel channel = CreateConfiguredChannel(attempt);
                attempt.AttachChannel(channel);
                await SendAndAwaitResponseAsync(attempt, email, passwordHash);
            }
            catch (EndpointNotFoundException ex)
            {
                RecordFailure(attempt, AuthenticationErrorType.ConnectionFailed, ex.GetType().Name);
            }
            catch (TimeoutException ex)
            {
                RecordFailure(attempt, AuthenticationErrorType.Timeout, ex.GetType().Name);
            }
            catch (CommunicationException ex)
            {
                RecordFailure(attempt, AuthenticationErrorType.CommunicationError, ex.GetType().Name);
            }
            catch (ConfigurationErrorsException ex)
            {
                RecordFailure(attempt, AuthenticationErrorType.ClientConfigurationInvalid, ex.GetType().Name);
            }
            catch (UriFormatException ex)
            {
                RecordFailure(attempt, AuthenticationErrorType.ClientConfigurationInvalid, ex.GetType().Name);
            }
            catch (ArgumentException ex)
            {
                RecordFailure(attempt, AuthenticationErrorType.ClientConfigurationInvalid, ex.GetType().Name);
            }
            catch (SecurityException ex)
            {
                RecordFailure(attempt, AuthenticationErrorType.ClientConfigurationInvalid, ex.GetType().Name);
            }
            catch (CryptographicException ex)
            {
                RecordFailure(attempt, AuthenticationErrorType.ClientConfigurationInvalid, ex.GetType().Name);
            }
            catch (InvalidOperationException) when (attempt.HasCompleted)
            {
                // Cancellation or a channel fault already completed the attempt before WCF observed Abort().
            }
            finally
            {
                attempt.ReleaseChannel(_logger);
            }
            return await attempt.Completion;
        }

        private ILoginRequestChannel CreateConfiguredChannel(IUserLoginCallback callback)
        {
            ILoginRequestChannel channel;
            try
            {
                channel = _createChannel(callback);
            }
            catch (InvalidOperationException ex)
            {
                throw new ConfigurationErrorsException(ChannelConfigurationFailureMessage, ex);
            }
            return channel;
        }

        private async Task SendAndAwaitResponseAsync(LoginAttemptCallback attempt, string email, string passwordHash)
        {
            ILoginRequestChannel channel = attempt.Channel;
            using (var deadlineCancellation = new CancellationTokenSource())
            {
                Task deadlineTask = WatchResponseDeadlineAsync(attempt, channel.ResponseTimeout,
                    deadlineCancellation.Token);
                try
                {
                    await OpenAndSendAsync(attempt, email, passwordHash);
                    await attempt.Completion;
                }
                finally
                {
                    deadlineCancellation.Cancel();
                    await deadlineTask;
                }
            }
        }

        private static async Task OpenAndSendAsync(LoginAttemptCallback attempt, string email, string passwordHash)
        {
            if (!attempt.HasCompleted)
            {
                await attempt.Channel.OpenAsync();
                if (!attempt.HasCompleted)
                {
                    await attempt.Channel.LoginAsync(email, passwordHash);
                }
            }
        }

        private async Task WatchResponseDeadlineAsync(LoginAttemptCallback attempt, TimeSpan responseTimeout,
            CancellationToken cancellationToken)
        {
            try
            {
                await _delayAsync(responseTimeout, cancellationToken);
                RecordFailure(attempt, AuthenticationErrorType.Timeout, nameof(TimeoutException));
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                // The attempt already finished; cancellation only releases its deadline timer.
            }
        }

        private void RecordFailure(LoginAttemptCallback attempt, AuthenticationErrorType failure, string exceptionType)
        {
            if (attempt.HasRecordedFailure(failure))
            {
                attempt.AbortChannel();
                _logger.Warning(LoginFailureTemplate, failure, exceptionType);
            }
        }
    }
}
