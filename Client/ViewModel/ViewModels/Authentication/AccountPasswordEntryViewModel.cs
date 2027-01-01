using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;

using Model.Services;
using TrickTakingMissions.Rules.Rules;
using ViewModel.Base;
using ViewModel.Constants;
using ViewModel.Services;

namespace ViewModel.ViewModels
{
    /// <summary>Shares password-entry presentation while preserving distinct reset and authenticated
    /// operations.</summary>
    public class AccountPasswordEntryViewModel : ViewModelBase, IDisposable
    {
        private readonly AccountCredentialUiContext _services;
        private readonly CancellationTokenSource _updateCancellation = new CancellationTokenSource();
        private string _resetAuthorizationToken;
        private string _currentPassword;
        private string _newPassword;
        private string _confirmPassword;
        private bool _isBusy;
        private bool _isDisposed;
        private string _feedbackResourceKey = AccountCredentialFeedback.PasswordInstructionsKey;

        protected AccountPasswordEntryViewModel(AccountCredentialUiContext services, bool isCurrentPasswordRequired,
            string resetAuthorizationToken)
        {
            _services = services;
            IsCurrentPasswordRequired = isCurrentPasswordRequired;
            _resetAuthorizationToken = resetAuthorizationToken;
            ConfirmCommand = new AsyncRelayCommand(ConfirmAsync, CanConfirm);
            CloseCommand = new RelayCommand(OnCloseRequested, CanCloseDialog);
        }

        public event EventHandler CloseRequested;

        public bool IsCurrentPasswordRequired { get; }

        public bool HasPasswordBeenUpdated { get; private set; }

        public bool IsPasswordUpdateUnconfirmed { get; private set; }

        public bool IsSignInRequired => HasPasswordBeenUpdated || IsPasswordUpdateUnconfirmed;

        public string CurrentPassword
        {
            get => _currentPassword;
            set
            {
                SetProperty(ref _currentPassword, value);
                RefreshCommands();
            }
        }

        public string NewPassword
        {
            get => _newPassword;
            set
            {
                SetProperty(ref _newPassword, value);
                RefreshCommands();
            }
        }

        public string ConfirmPassword
        {
            get => _confirmPassword;
            set
            {
                SetProperty(ref _confirmPassword, value);
                RefreshCommands();
            }
        }

        public bool IsBusy
        {
            get => _isBusy;
            private set
            {
                SetProperty(ref _isBusy, value);
                RefreshCommands();
            }
        }

        public string FeedbackResourceKey
        {
            get => _feedbackResourceKey;
            private set => SetProperty(ref _feedbackResourceKey, value);
        }

        public ICommand ConfirmCommand { get; }

        public ICommand CloseCommand { get; }

        public void Dispose()
        {
            if (!_isDisposed)
            {
                _isDisposed = true;
                _updateCancellation.Cancel();
                _updateCancellation.Dispose();
                _resetAuthorizationToken = null;
                ClearPasswords();
            }
        }

        protected void OnCloseRequested()
        {
            CloseRequested?.Invoke(this, EventArgs.Empty);
        }

        private void RefreshCommands()
        {
            NotifyAllCommandsCanExecuteChanged();
        }

        private bool CanConfirm()
        {
            return !_isDisposed && !IsBusy && !IsSignInRequired && AccountCredentialRules.IsPasswordValid(
                NewPassword) && NewPassword == ConfirmPassword && (!IsCurrentPasswordRequired ||
                !string.IsNullOrEmpty(CurrentPassword));
        }

        private async Task ConfirmAsync()
        {
            if (CanConfirm())
            {
                IsBusy = true;
                CancellationToken cancellationToken = _updateCancellation.Token;
                try
                {
                    AccountCredentialOperation operation = IsCurrentPasswordRequired
                        ? AccountCredentialOperation.ChangeOwnPassword
                        : AccountCredentialOperation.ResetPassword;
                    AccountCredentialResult notice = await _services.Client.ExecuteAsync(operation,
                        new AccountCredentialSubmission
                        {
                            CurrentPassword = CurrentPassword,
                            NewPassword = NewPassword,
                            AccountSessionToken = IsCurrentPasswordRequired
                                ? _services.UserSession?.CurrentUser?.AccountSessionToken
                                : null,
                            PasswordResetAuthorizationToken = _resetAuthorizationToken
                        }, cancellationToken);
                    if (!_isDisposed)
                    {
                        ApplyPasswordNotice(notice);
                    }
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    // Disposal cannot undo a password update; pending requests are never sent again automatically.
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

        private void ApplyPasswordNotice(AccountCredentialResult notice)
        {
            AccountCredentialClientStatus status = ResolvePasswordStatus(notice);
            FeedbackResourceKey = IsCurrentPasswordRequired && status == AccountCredentialClientStatus.NotAllowed
                ? AccountCredentialFeedback.ChangePasswordNotAllowedKey
                : AccountCredentialFeedback.CreateResourceKey(status);
            if (status == AccountCredentialClientStatus.PasswordUpdated)
            {
                CompleteUpdate();
            }
            else if (status == AccountCredentialClientStatus.PasswordUpdateUnconfirmed)
            {
                IsPasswordUpdateUnconfirmed = true;
                ClearPasswords();
                OnPropertyChanged(nameof(IsPasswordUpdateUnconfirmed));
                OnPropertyChanged(nameof(IsSignInRequired));
            }
        }

        private static AccountCredentialClientStatus ResolvePasswordStatus(AccountCredentialResult notice)
        {
            AccountCredentialClientStatus status = AccountCredentialClientStatus.PasswordUpdateUnconfirmed;
            switch (notice?.Status)
            {
                case AccountCredentialClientStatus.PasswordUpdated:
                case AccountCredentialClientStatus.PasswordUpdateUnconfirmed:
                case AccountCredentialClientStatus.InvalidInput:
                case AccountCredentialClientStatus.NotAllowed:
                case AccountCredentialClientStatus.RetryLater:
                case AccountCredentialClientStatus.Unavailable:
                case AccountCredentialClientStatus.ConnectionFailed:
                case AccountCredentialClientStatus.ConnectionTimeout:
                case AccountCredentialClientStatus.ClientConfigurationInvalid:
                    status = notice.Status;
                    break;
            }
            return status;
        }

        private void CompleteUpdate()
        {
            HasPasswordBeenUpdated = true;
            ClearPasswords();
            OnPropertyChanged(nameof(HasPasswordBeenUpdated));
            OnPropertyChanged(nameof(IsSignInRequired));
        }

        private bool CanCloseDialog()
        {
            return !IsBusy;
        }

        private void ClearPasswords()
        {
            CurrentPassword = string.Empty;
            NewPassword = string.Empty;
            ConfirmPassword = string.Empty;
        }
    }
}
