using System;
using System.ServiceModel;
using System.Threading.Tasks;
using Model.GameServices;
using TrickTakingMissions.Logging.Abstractions.Ports;
using UserContract = Model.GameServices.User;

namespace Model.Services
{
    /// <summary>Completes one duplex login once and isolates callbacks from retired attempts.</summary>
    [CallbackBehavior(UseSynchronizationContext = false, ConcurrencyMode = ConcurrencyMode.Multiple)]
    internal sealed class LoginAttemptCallback : IUserLoginCallback
    {
        private const string ChannelUnavailableTemplate =
            "Login channel became unavailable before its result was received.";
        private readonly ILoggerService _logger;
        private readonly object _completionGate = new object();
        private readonly TaskCompletionSource<LoginCompletedEventArgs> _completion =
            new TaskCompletionSource<LoginCompletedEventArgs>(TaskCreationOptions.RunContinuationsAsynchronously);
        private ILoginRequestChannel _channel;

        internal LoginAttemptCallback(ILoggerService logger)
        {
            _logger = logger;
        }

        internal ILoginRequestChannel Channel => _channel;

        internal Task<LoginCompletedEventArgs> Completion => _completion.Task;

        internal bool HasCompleted => _completion.Task.IsCompleted;

        internal bool IsCanceled { get; private set; }

        internal AuthenticationErrorType? Failure { get; private set; }

        public void LoginResult(bool isSuccessful, string message, UserContract user)
        {
            var result = new LoginCompletedEventArgs(isSuccessful, message, UserContractMapper.MapUser(user));
            HasCommittedCompletion(result, null, false);
        }

        internal void AttachChannel(ILoginRequestChannel channel)
        {
            channel.Faulted += OnChannelUnavailable;
            channel.Closed += OnChannelUnavailable;
            bool shouldAbort;
            lock (_completionGate)
            {
                _channel = channel;
                shouldAbort = HasCompleted;
            }
            if (shouldAbort)
            {
                channel.Abort();
            }
        }

        internal bool HasRecordedFailure(AuthenticationErrorType failure)
        {
            return HasCommittedCompletion(null, failure, false);
        }

        internal void Cancel()
        {
            HasCommittedCompletion(null, null, true);
            AbortChannel();
        }

        internal void AbortChannel()
        {
            ILoginRequestChannel channel;
            lock (_completionGate)
            {
                channel = _channel;
            }
            channel?.Abort();
        }

        internal void ReleaseChannel(ILoggerService logger)
        {
            ILoginRequestChannel channel;
            lock (_completionGate)
            {
                channel = _channel;
                _channel = null;
            }
            if (channel != null)
            {
                channel.Faulted -= OnChannelUnavailable;
                channel.Closed -= OnChannelUnavailable;
                GameChannelCloser.CloseChannel(channel, logger);
            }
        }

        private void OnChannelUnavailable(object sender, EventArgs eventArgs)
        {
            if (HasRecordedFailure(AuthenticationErrorType.ConnectionFailed))
            {
                _logger.Warning(ChannelUnavailableTemplate);
                AbortChannel();
            }
        }

        private bool HasCommittedCompletion(LoginCompletedEventArgs result, AuthenticationErrorType? failure,
            bool isCanceled)
        {
            bool hasCompleted = false;
            lock (_completionGate)
            {
                if (!HasCompleted)
                {
                    Failure = failure;
                    IsCanceled = isCanceled;
                    hasCompleted = _completion.TrySetResult(result);
                }
            }
            return hasCompleted;
        }
    }
}
