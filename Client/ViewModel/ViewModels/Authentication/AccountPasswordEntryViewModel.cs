using System;
using System.Threading.Tasks;
using System.Windows.Input;

using Model.AccountCredentialService;
using Model.Services;
using Model.Session;
using TrickTakingMissions.Rules.Rules;
using ViewModel.Base;
using ViewModel.Services;

namespace ViewModel.ViewModels
{
    /// <summary>Shares password-entry presentation while preserving distinct reset and authenticated
    /// operations.</summary>
    public class AccountPasswordEntryViewModel : ViewModelBase, IDisposable
    {
        private readonly AccountCredentialUiServices _services;
        private readonly string _resetAuthorizationToken;
        private string _currentPassword;
        private string _newPassword;
        private string _confirmPassword;
        private bool _isBusy;
        private bool _isDisposed;
        private string _feedbackResourceKey = "Credential_PasswordInstructions";
        protected AccountPasswordEntryViewModel(AccountCredentialUiServices services, bool isCurrentPasswordRequired,
            string resetAuthorizationToken)
        {
            _services = services;
            IsCurrentPasswordRequired = isCurrentPasswordRequired;
            _resetAuthorizationToken = resetAuthorizationToken;
            ConfirmCommand = new AsyncRelayCommand(ConfirmAsync, CanConfirm);
            CloseCommand = new RelayCommand(CloseDialog, CanCloseDialog);
        }

        public event Action RequestClose;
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

        public string FeedbackResourceKey { get => _feedbackResourceKey; private set => SetProperty(
            ref _feedbackResourceKey, value); }
        public ICommand ConfirmCommand { get; }
        public ICommand CloseCommand { get; }

        private static void RefreshCommands()
        {
            CommandManager.InvalidateRequerySuggested();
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
                try
                {
                    AccountCredentialNotice notice = await _services.Client.ExecuteAsync(IsCurrentPasswordRequired
                        ? AccountCredentialOperation.ChangeOwnPassword : AccountCredentialOperation.ResetPassword,
                        new AccountCredentialSubmission { CurrentPassword = CurrentPassword,
                        NewPassword = NewPassword, AccountSessionToken = IsCurrentPasswordRequired
                        ? UserSession.Current.CurrentUser?.AccountSessionToken : null,
                        PasswordResetAuthorizationToken = _resetAuthorizationToken });
                    if (!_isDisposed)
                    {
                        ApplyPasswordNotice(notice);
                    }
                }
                finally
                {
                    IsBusy = false;
                }
            }
        }

        private void ApplyPasswordNotice(AccountCredentialNotice notice)
        {
            FeedbackResourceKey = "Credential_" + notice.Status;
            if (notice.Status == "PasswordUpdated")
            {
                CompleteUpdate();
            }
            else if (notice.Status == "PasswordUpdateUnconfirmed")
            {
                IsPasswordUpdateUnconfirmed = true;
                ClearPasswords();
                OnPropertyChanged(nameof(IsPasswordUpdateUnconfirmed));
                OnPropertyChanged(nameof(IsSignInRequired));
            }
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

        private void CloseDialog()
        {
            RequestClose?.Invoke();
        }

        public void Dispose()
        {
            _isDisposed = true;
            ClearPasswords();
        }

        private void ClearPasswords()
        {
            CurrentPassword = string.Empty;
            NewPassword = string.Empty;
            ConfirmPassword = string.Empty;
        }
    }
}
