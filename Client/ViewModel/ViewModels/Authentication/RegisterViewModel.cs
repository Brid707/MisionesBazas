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
    /// <summary>Registers a pending account and waits for authoritative email verification before returning to
    /// login.</summary>
    public sealed class RegisterViewModel : ViewModelBase, System.IDisposable
    {
        private readonly ViewModelUiContext _uiServices;
        private readonly AccountCredentialUiContext _credentials;
        private string _email;
        private string _username;
        private string _password;
        private string _passwordConfirm;
        private bool _isLoading;
        private bool _isDisposed;
        private string _feedbackResourceKey = AccountCredentialFeedback.RegistrationInstructionsKey;

        public RegisterViewModel(ViewModelUiContext uiServices, AccountCredentialUiContext credentials)
        {
            _uiServices = uiServices;
            _credentials = credentials;
            BackCommand = new RelayCommand(GoBack);
            SubmitCommand = new AsyncRelayCommand(SubmitAsync, CanSubmit);
        }

        public string Email
        {
            get => _email;
            set
            {
                SetProperty(ref _email, value);
                RefreshCommands();
            }
        }

        public string Username
        {
            get => _username;
            set
            {
                SetProperty(ref _username, value);
                RefreshCommands();
            }
        }

        public string Password
        {
            get => _password;
            set
            {
                SetProperty(ref _password, value);
                RefreshCommands();
            }
        }

        public string PasswordConfirm
        {
            get => _passwordConfirm;
            set
            {
                SetProperty(ref _passwordConfirm, value);
                RefreshCommands();
            }
        }

        public bool IsLoading
        {
            get => _isLoading;
            private set
            {
                SetProperty(ref _isLoading, value);
                RefreshCommands();
            }
        }

        public string FeedbackResourceKey
        {
            get => _feedbackResourceKey;
            private set => SetProperty(ref _feedbackResourceKey, value);
        }

        public ICommand BackCommand { get; }

        public ICommand SubmitCommand { get; }

        private void RefreshCommands()
        {
            NotifyAllCommandsCanExecuteChanged();
        }

        private bool CanSubmit()
        {
            return !_isDisposed && !IsLoading && AccountCredentialRules.IsEmailValid(Email?.Trim()) &&
                !string.IsNullOrWhiteSpace(Username) && AccountCredentialRules.IsPasswordValid(Password) &&
                Password == PasswordConfirm;
        }

        private void GoBack()
        {
            Password = string.Empty;
            PasswordConfirm = string.Empty;
            _uiServices.NavigationService.GoBack();
        }

        private async Task SubmitAsync()
        {
            if (CanSubmit())
            {
                await RegisterPendingAccountAsync();
            }
        }

        private async Task RegisterPendingAccountAsync()
        {
            IsLoading = true;
            try
            {
                string email = Email.Trim();
                AccountCredentialNotice notice = await _credentials.Client.ExecuteAsync(
                    AccountCredentialOperation.RegisterPendingAccount,
                    new AccountCredentialSubmission
                    {
                        Email = email,
                        Username = Username?.Trim(),
                        NewPassword = Password,
                        EmailCultureName = _credentials.GetCultureName()
                    });
                if (!_isDisposed)
                {
                    FeedbackResourceKey = AccountCredentialFeedback.CreateResourceKey(notice.Status);
                    if (notice.Status == AccountCredentialFeedback.ChallengeIssuedStatus)
                    {
                        ShowVerification(notice, email);
                    }
                }
            }
            finally
            {
                IsLoading = false;
                Password = string.Empty;
                PasswordConfirm = string.Empty;
            }
        }

        public void Dispose()
        {
            _isDisposed = true;
            Password = string.Empty;
            PasswordConfirm = string.Empty;
        }

        private void ShowVerification(AccountCredentialNotice notice, string email)
        {
            if (_credentials.Dialogs.IsRegistrationVerified(new AccountEmailChallengeContext(notice, email, true)))
            {
                _uiServices.NavigationService.NavigateTo(ViewId.LoginPage);
            }
        }
    }
}
