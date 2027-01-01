using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;

using Model.Services;
using TrickTakingMissions.Rules.Rules;
using ViewModel.Base;
using ViewModel.Constants;
using ViewModel.Models;
using ViewModel.Services;

namespace ViewModel.ViewModels
{
    /// <summary>Shares cancellable code entry and resend timing while retaining each dialog's purpose.</summary>
    public class EmailChallengeViewModel : ViewModelBase, IDisposable
    {
        private static readonly TimeSpan ResendRefreshInterval = TimeSpan.FromSeconds(1);
        private readonly AccountCredentialUiContext _services;
        private readonly AccountEmailChallengeContext _context;
        private readonly SynchronizationContext _uiContext;
        private readonly Timer _timer;
        private readonly CancellationTokenSource _challengeCancellation = new CancellationTokenSource();
        private string _verificationCode;
        private string _feedbackResourceKey;
        private bool _isBusy;
        private bool _isDisposed;
        private bool _isNewCodeRequired;

        public EmailChallengeViewModel(AccountCredentialUiContext services, AccountEmailChallengeContext context)
        {
            _services = services;
            _context = context;
            _uiContext = SynchronizationContext.Current;
            _feedbackResourceKey = context.IsRegistrationVerification
                ? AccountCredentialFeedback.RegistrationPendingKey
                : AccountCredentialFeedback.RecoveryRequestedKey;
            ConfirmCodeCommand = new AsyncRelayCommand(ConfirmAsync, CanConfirm);
            ResendCodeCommand = new AsyncRelayCommand(ResendAsync, CanResend);
            CloseCommand = new RelayCommand(OnCloseRequested);
            _timer = new Timer(OnTimerTick, null, ResendRefreshInterval, ResendRefreshInterval);
        }

        public event EventHandler CloseRequested;

        public event EventHandler<RecoveryAuthorizedEventArgs> RecoveryAuthorized;

        public bool HasEmailBeenVerified { get; private set; }

        public string MaskedEmail => _context.Notice?.MaskedEmail ?? string.Empty;

        public string TitleResourceKey => _context.IsRegistrationVerification
            ? AccountCredentialFeedback.VerifyEmailTitleKey
            : AccountCredentialFeedback.RecoveryCodeTitleKey;

        public string VerificationCode
        {
            get => _verificationCode;
            set
            {
                SetProperty(ref _verificationCode, value);
                NotifyAllCommandsCanExecuteChanged();
            }
        }

        public string FeedbackResourceKey
        {
            get => _feedbackResourceKey;
            private set => SetProperty(ref _feedbackResourceKey, value);
        }

        public bool IsBusy
        {
            get => _isBusy;
            private set
            {
                SetProperty(ref _isBusy, value);
                NotifyAllCommandsCanExecuteChanged();
            }
        }

        public int RemainingResendSeconds
        {
            get
            {
                DateTime nextResendUtc = _context.Notice?.NextResendAllowedAtUtc ?? DateTime.UtcNow;
                double remainingSeconds = Math.Ceiling((nextResendUtc - DateTime.UtcNow).TotalSeconds);
                return (int)Math.Max(0, Math.Min(int.MaxValue, remainingSeconds));
            }
        }

        public ICommand ConfirmCodeCommand { get; }

        public ICommand ResendCodeCommand { get; }

        public ICommand CloseCommand { get; }

        public void Dispose()
        {
            if (!_isDisposed)
            {
                _isDisposed = true;
                _timer.Dispose();
                _challengeCancellation.Cancel();
                _challengeCancellation.Dispose();
                VerificationCode = string.Empty;
            }
        }

        protected void OnCloseRequested()
        {
            Dispose();
            CloseRequested?.Invoke(this, EventArgs.Empty);
        }

        protected void RequireNewCode(string feedbackResourceKey)
        {
            if (!_isDisposed)
            {
                _isNewCodeRequired = true;
                VerificationCode = string.Empty;
                FeedbackResourceKey = feedbackResourceKey;
            }
        }

        private bool CanConfirm()
        {
            return !IsBusy && !_isDisposed && !_isNewCodeRequired &&
                _context.Notice != null && _context.Notice.ChallengeId != Guid.Empty &&
                AccountCredentialRules.IsVerificationCodeValid(VerificationCode);
        }

        private bool CanResend()
        {
            return !IsBusy && !_isDisposed && RemainingResendSeconds == 0;
        }

        private async Task ConfirmAsync()
        {
            if (CanConfirm())
            {
                AccountCredentialOperation operation = _context.IsRegistrationVerification
                    ? AccountCredentialOperation.ConfirmRegistrationEmail
                    : AccountCredentialOperation.ConfirmRecoveryCode;
                await ExecuteChallengeAsync(operation, new AccountCredentialSubmission
                {
                    ChallengeId = _context.Notice.ChallengeId,
                    VerificationCode = VerificationCode
                });
            }
        }

        private async Task ResendAsync()
        {
            if (CanResend())
            {
                AccountCredentialOperation operation = _context.IsRegistrationVerification
                    ? AccountCredentialOperation.ResendRegistrationCode
                    : AccountCredentialOperation.ResendRecoveryCode;
                await ExecuteChallengeAsync(operation, new AccountCredentialSubmission
                {
                    ChallengeId = _context.Notice?.ChallengeId ?? Guid.Empty,
                    Email = _context.Email,
                    EmailCultureName = _services.GetCultureName()
                });
            }
        }

        private async Task ExecuteChallengeAsync(AccountCredentialOperation operation,
            AccountCredentialSubmission submission)
        {
            IsBusy = true;
            CancellationToken cancellationToken = _challengeCancellation.Token;
            try
            {
                AccountCredentialResult notice = await _services.Client.ExecuteAsync(operation, submission,
                    cancellationToken);
                if (!_isDisposed)
                {
                    ApplyResponse(operation, notice);
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                // Closing aborts the local channel; a request already accepted by the server may still complete.
            }
            finally
            {
                if (!_isDisposed)
                {
                    IsBusy = false;
                }
            }
        }

        private void ApplyResponse(AccountCredentialOperation operation, AccountCredentialResult notice)
        {
            if (operation == AccountCredentialOperation.ConfirmRegistrationEmail ||
                operation == AccountCredentialOperation.ConfirmRecoveryCode)
            {
                ApplyConfirmation(notice);
            }
            else
            {
                ApplyResend(notice);
            }
        }

        private void ApplyConfirmation(AccountCredentialResult notice)
        {
            AccountCredentialClientStatus status = ResolveConfirmationStatus(notice);
            FeedbackResourceKey = AccountCredentialFeedback.CreateResourceKey(status);
            _isNewCodeRequired = status == AccountCredentialClientStatus.CodeExpired ||
                status == AccountCredentialClientStatus.CodeUnavailable ||
                status == AccountCredentialClientStatus.AttemptsExceeded ||
                status == AccountCredentialClientStatus.EmailVerificationUnconfirmed;
            if (status == AccountCredentialClientStatus.EmailVerified)
            {
                HasEmailBeenVerified = true;
                OnCloseRequested();
            }
            else if (status == AccountCredentialClientStatus.CodeConfirmed)
            {
                RecoveryAuthorized?.Invoke(this,
                    new RecoveryAuthorizedEventArgs(notice.PasswordResetAuthorizationToken));
            }
        }

        private AccountCredentialClientStatus ResolveConfirmationStatus(AccountCredentialResult notice)
        {
            AccountCredentialClientStatus status = AccountCredentialClientStatus.Unavailable;
            if (notice == null && _context.IsRegistrationVerification)
            {
                status = AccountCredentialClientStatus.EmailVerificationUnconfirmed;
            }
            else if (notice != null && AccountEmailChallengeResponseValidator.HasExpectedConfirmation(notice,
                _context.IsRegistrationVerification))
            {
                status = notice.Status;
            }
            return status;
        }

        private void ApplyResend(AccountCredentialResult notice)
        {
            FeedbackResourceKey = AccountCredentialFeedback.CreateResourceKey(
                AccountCredentialClientStatus.Unavailable);
            if (AccountEmailChallengeResponseValidator.HasValidIssuedChallenge(notice))
            {
                _context.Notice = notice;
                _isNewCodeRequired = false;
                VerificationCode = string.Empty;
                FeedbackResourceKey = AccountCredentialFeedback.ResendRequestedKey;
                OnPropertyChanged(nameof(MaskedEmail));
                RefreshTimer();
            }
            else if (notice != null && AccountEmailChallengeResponseValidator.IsExpectedRejection(notice.Status))
            {
                FeedbackResourceKey = AccountCredentialFeedback.CreateResourceKey(notice.Status);
            }
        }

        private void OnTimerTick(object state)
        {
            if (_uiContext != null && !_isDisposed)
            {
                _uiContext.Post(_ => RefreshTimer(), null);
            }
        }

        private void RefreshTimer()
        {
            if (!_isDisposed)
            {
                OnPropertyChanged(nameof(RemainingResendSeconds));
                NotifyAllCommandsCanExecuteChanged();
            }
        }
    }
}
