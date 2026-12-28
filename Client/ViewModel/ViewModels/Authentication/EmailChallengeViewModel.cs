using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using Model.AccountCredentialService;
using Model.Services;
using TrickTakingMissions.Rules.Rules;
using ViewModel.Base;
using ViewModel.Constants;
using ViewModel.Models;
using ViewModel.Services;

namespace ViewModel.ViewModels
{
    /// <summary>Shares code entry and resend timing; each dialog retains its own immutable verification
    /// purpose.</summary>
    public class EmailChallengeViewModel : ViewModelBase, IDisposable
    {
        private readonly AccountCredentialUiContext _services;
        private readonly AccountEmailChallengeContext _context;
        private readonly SynchronizationContext _uiContext;
        private readonly Timer _timer;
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
            _timer = new Timer(OnTimerTick, null, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1));
        }

        public event EventHandler CloseRequested;

        public event EventHandler<RecoveryAuthorizedEventArgs> RecoveryAuthorized;

        public bool HasEmailBeenVerified { get; private set; }

        public string MaskedEmail => _context.Notice.MaskedEmail;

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

        public int RemainingResendSeconds => Math.Max(0, (int)Math.Ceiling((
            _context.Notice.NextResendAllowedAtUtc.GetValueOrDefault(DateTime.UtcNow) - DateTime.UtcNow).TotalSeconds));

        public ICommand ConfirmCodeCommand { get; }

        public ICommand ResendCodeCommand { get; }

        public ICommand CloseCommand { get; }

        private bool CanConfirm()
        {
            return !IsBusy && !_isDisposed && !_isNewCodeRequired &&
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
                IsBusy = true;
                try
                {
                    AccountCredentialOperation operation = _context.IsRegistrationVerification
                        ? AccountCredentialOperation.ConfirmRegistrationEmail
                        : AccountCredentialOperation.ConfirmRecoveryCode;
                    AccountCredentialNotice notice = await _services.Client.ExecuteAsync(operation,
                        new AccountCredentialSubmission
                        {
                            ChallengeId = _context.Notice.ChallengeId,
                            VerificationCode = VerificationCode
                        });
                    if (!_isDisposed)
                    {
                        ApplyConfirmation(notice);
                    }
                }
                finally
                {
                    IsBusy = false;
                }
            }
        }

        private void ApplyConfirmation(AccountCredentialNotice notice)
        {
            FeedbackResourceKey = AccountCredentialFeedback.CreateResourceKey(notice.Status);
            _isNewCodeRequired = notice.Status == AccountCredentialFeedback.CodeExpiredStatus ||
                notice.Status == AccountCredentialFeedback.CodeUnavailableStatus ||
                notice.Status == AccountCredentialFeedback.AttemptsExceededStatus;
            if (notice.Status == AccountCredentialFeedback.EmailVerifiedStatus)
            {
                HasEmailBeenVerified = true;
                OnCloseRequested();
            }
            else if (notice.Status == AccountCredentialFeedback.CodeConfirmedStatus)
            {
                RecoveryAuthorized?.Invoke(this,
                    new RecoveryAuthorizedEventArgs(notice.PasswordResetAuthorizationToken));
            }
        }

        private async Task ResendAsync()
        {
            if (CanResend())
            {
                IsBusy = true;
                try
                {
                    AccountCredentialOperation operation = _context.IsRegistrationVerification
                        ? AccountCredentialOperation.ResendRegistrationCode
                        : AccountCredentialOperation.ResendRecoveryCode;
                    AccountCredentialNotice notice = await _services.Client.ExecuteAsync(operation,
                        new AccountCredentialSubmission
                        {
                            ChallengeId = _context.Notice.ChallengeId,
                            Email = _context.Email,
                            EmailCultureName = _services.GetCultureName()
                        });
                    if (!_isDisposed)
                    {
                        ApplyResend(notice);
                    }
                }
                finally
                {
                    IsBusy = false;
                }
            }
        }

        private void ApplyResend(AccountCredentialNotice notice)
        {
            if (notice.Status == AccountCredentialFeedback.ChallengeIssuedStatus)
            {
                _context.Notice = notice;
                _isNewCodeRequired = false;
                VerificationCode = string.Empty;
                FeedbackResourceKey = AccountCredentialFeedback.ResendRequestedKey;
                OnPropertyChanged(nameof(MaskedEmail));
            }
            else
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

        protected void OnCloseRequested()
        {
            CloseRequested?.Invoke(this, EventArgs.Empty);
        }

        public void Dispose()
        {
            _isDisposed = true;
            _timer.Dispose();
            VerificationCode = string.Empty;
        }
    }
}
