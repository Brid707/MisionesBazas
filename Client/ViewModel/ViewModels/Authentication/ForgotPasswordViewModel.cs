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
    /// <summary>Requests recovery without revealing whether the typed email identifies an account.</summary>
    public sealed class ForgotPasswordViewModel : ViewModelBase, IDisposable
    {
        private const string RecoveryPresentationFailureTemplate =
            "Recovery presentation failed. ExceptionType={ExceptionType}.";
        private readonly AccountCredentialUiContext _services;
        private readonly CancellationTokenSource _requestCancellation = new CancellationTokenSource();
        private string _email;
        private bool _isBusy;
        private bool _isDisposed;
        private bool _isRecoveryChallengeActive;
        private string _feedbackResourceKey = string.Empty;

        public ForgotPasswordViewModel(AccountCredentialUiContext services)
        {
            _services = services;
            SendCommand = new AsyncRelayCommand(SendAsync, CanSend);
            CloseCommand = new RelayCommand(CloseDialog);
        }

        public event EventHandler CloseRequested;

        public event EventHandler<EmailSubmittedEventArgs> EmailSubmitted;

        public string Email
        {
            get => _email;
            set
            {
                SetProperty(ref _email, value);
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

        public bool IsRecoveryChallengeActive
        {
            get => _isRecoveryChallengeActive;
            private set
            {
                if (IsPropertyUpdated(ref _isRecoveryChallengeActive, value))
                {
                    OnPropertyChanged(nameof(IsEmailEntryVisible));
                }
            }
        }

        public bool IsEmailEntryVisible => !IsRecoveryChallengeActive;

        public ICommand SendCommand { get; }

        public ICommand CloseCommand { get; }

        /// <summary>Restores email entry when the presentation adapter cannot display code entry.</summary>
        public void ReportRecoveryPresentationFailure(AccountCredentialDialogException ex)
        {
            if (!_isDisposed)
            {
                _services.Logger?.Warning(RecoveryPresentationFailureTemplate,
                    ex.InnerException?.GetType().Name ?? ex.GetType().Name);
                IsRecoveryChallengeActive = false;
                FeedbackResourceKey = AccountCredentialFeedback.RecoveryViewUnavailableKey;
            }
        }

        public void Dispose()
        {
            if (!_isDisposed)
            {
                _isDisposed = true;
                _requestCancellation.Cancel();
                _requestCancellation.Dispose();
            }
        }

        private bool CanSend()
        {
            return !_isDisposed && !IsBusy && !IsRecoveryChallengeActive &&
                AccountCredentialRules.IsEmailValid(Email?.Trim());
        }

        private async Task SendAsync()
        {
            if (CanSend())
            {
                IsBusy = true;
                CancellationToken cancellationToken = _requestCancellation.Token;
                try
                {
                    string email = Email.Trim();
                    AccountCredentialResult notice = await _services.Client.ExecuteAsync(
                        AccountCredentialOperation.RequestPasswordRecovery,
                        new AccountCredentialSubmission
                        {
                            Email = email,
                            EmailCultureName = _services.GetCultureName()
                        }, cancellationToken);
                    if (!_isDisposed)
                    {
                        ApplyRecoveryNotice(notice, email);
                    }
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    // Closing cancels the local request; it does not recall mail already accepted by the server.
                }
                catch (AccountCredentialDialogException ex)
                {
                    ReportRecoveryPresentationFailure(ex);
                }
                finally
                {
                    if (!_isDisposed)
                    {
                        IsBusy = false;
                    }
                }
            }
        }

        private void ApplyRecoveryNotice(AccountCredentialResult notice, string email)
        {
            FeedbackResourceKey = AccountCredentialFeedback.CreateResourceKey(
                AccountCredentialClientStatus.Unavailable);
            if (AccountEmailChallengeResponseValidator.HasValidIssuedChallenge(notice))
            {
                EmailSubmitted?.Invoke(this,
                    new EmailSubmittedEventArgs(new AccountEmailChallengeContext(notice, email, false)));
                if (!_isDisposed)
                {
                    IsRecoveryChallengeActive = true;
                    FeedbackResourceKey = AccountCredentialFeedback.RecoveryRequestedKey;
                }
            }
            else if (notice != null && IsExpectedRequestRejection(notice.Status))
            {
                FeedbackResourceKey = AccountCredentialFeedback.CreateResourceKey(notice.Status);
            }
        }

        private static bool IsExpectedRequestRejection(AccountCredentialClientStatus status)
        {
            return status == AccountCredentialClientStatus.InvalidInput ||
                status == AccountCredentialClientStatus.RetryLater ||
                status == AccountCredentialClientStatus.ConnectionFailed ||
                status == AccountCredentialClientStatus.ConnectionTimeout ||
                status == AccountCredentialClientStatus.ClientConfigurationInvalid;
        }

        private void CloseDialog()
        {
            Dispose();
            CloseRequested?.Invoke(this, EventArgs.Empty);
        }
    }
}
