using System;
using System.Threading.Tasks;
using System.Windows.Input;
using Model.AccountCredentialService;
using Model.Services;
using TrickTakingMissions.Rules.Rules;
using ViewModel.Base;
using ViewModel.Models;
using ViewModel.Services;

namespace ViewModel.ViewModels
{
    /// <summary>Requests recovery without revealing whether the typed email identifies an account.</summary>
    public sealed class ForgotPasswordViewModel : ViewModelBase, IDisposable
    {
        private readonly AccountCredentialUiServices _services;
        private string _email;
        private bool _isBusy;
        private bool _isDisposed;
        private bool _isRecoveryChallengeActive;
        private string _feedbackResourceKey = string.Empty;
        public ForgotPasswordViewModel(AccountCredentialUiServices services)
        {
            _services = services;
            SendCommand = new AsyncRelayCommand(SendAsync, CanSend);
            CloseCommand = new RelayCommand(CloseDialog);
        }

        public event Action RequestClose;
        public event Action<AccountEmailChallengeContext> EmailSubmitted;
        public string Email
        {
            get => _email;
            set
            {
                SetProperty(ref _email, value);
                NotifyAllCommandsCanExecuteChanged();
            }
        }

        public string FeedbackResourceKey { get => _feedbackResourceKey; private set => SetProperty(
            ref _feedbackResourceKey, value); }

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
                if (SetProperty(ref _isRecoveryChallengeActive, value))
                {
                    OnPropertyChanged(nameof(IsEmailEntryVisible));
                }
            }
        }

        public bool IsEmailEntryVisible => !IsRecoveryChallengeActive;

        public ICommand SendCommand { get; }
        public ICommand CloseCommand { get; }

        private bool CanSend()
        {
            return !_isDisposed && !IsBusy && AccountCredentialRules.IsEmailValid(Email?.Trim());
        }

        private async Task SendAsync()
        {
            if (CanSend())
            {
                IsBusy = true;
                try
                {
                    string email = Email.Trim();
                    AccountCredentialNotice notice = await _services.Client.ExecuteAsync(
                        AccountCredentialOperation.RequestPasswordRecovery,
                        new AccountCredentialSubmission
                        {
                            Email = email,
                            EmailCultureName = _services.GetCultureName()
                        });
                    if (!_isDisposed)
                    {
                        ApplyRecoveryNotice(notice, email);
                    }
                }
                finally
                {
                    IsBusy = false;
                }
            }
        }

        private void ApplyRecoveryNotice(AccountCredentialNotice notice, string email)
        {
            FeedbackResourceKey = "Credential_" + notice.Status;
            if (notice.Status == "ChallengeIssued")
            {
                IsRecoveryChallengeActive = true;
                EmailSubmitted?.Invoke(new AccountEmailChallengeContext(notice, email, false));
            }
        }

        public void Dispose()
        {
            _isDisposed = true;
        }

        private void CloseDialog()
        {
            RequestClose?.Invoke();
        }
    }
}
