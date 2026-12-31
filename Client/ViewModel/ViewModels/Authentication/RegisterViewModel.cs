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
    /// <summary>Registers once and validates the server response before presenting email verification.</summary>
    public sealed class RegisterViewModel : ViewModelBase, IDisposable
    {
        private const AccountCredentialClientStatus ChallengeIssuedStatus =
            AccountCredentialClientStatus.ChallengeIssued;
        private const string UnconfirmedFeedbackKey = AccountCredentialFeedback.RegistrationUnconfirmedKey;
        private const string DialogUnavailableFeedbackKey =
            AccountCredentialFeedback.RegistrationVerificationUnavailableKey;
        private const string MaskedEmailMarker = "***";
        private const string InvalidResponseTemplate = "Registration response was incomplete or unsupported.";
        private const string DialogFailureTemplate =
            "Registration verification could not open. ExceptionType={ExceptionType}.";
        private readonly ViewModelUiContext _uiServices;
        private readonly AccountCredentialUiContext _credentials;
        private readonly CancellationTokenSource _registrationCancellation = new CancellationTokenSource();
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

        public void Dispose()
        {
            if (!_isDisposed)
            {
                _isDisposed = true;
                _registrationCancellation.Cancel();
                _registrationCancellation.Dispose();
                ClearPasswords();
            }
        }

        private void RefreshCommands()
        {
            NotifyAllCommandsCanExecuteChanged();
        }

        private bool CanSubmit()
        {
            return !_isDisposed && !IsLoading && AccountCredentialRules.IsEmailValid(Email?.Trim()) &&
                AccountUsernameRules.IsUsernameValid(Username?.Trim()) &&
                AccountCredentialRules.IsPasswordValid(Password) &&
                Password == PasswordConfirm;
        }

        private void GoBack()
        {
            ClearPasswords();
            _uiServices.NavigationService.GoBack();
        }

        private void ClearPasswords()
        {
            Password = string.Empty;
            PasswordConfirm = string.Empty;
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
            CancellationToken cancellationToken = _registrationCancellation.Token;
            string email = Email.Trim();
            try
            {
                AccountCredentialResult notice = await _credentials.Client.ExecuteAsync(
                    AccountCredentialOperation.RegisterPendingAccount,
                    new AccountCredentialSubmission
                    {
                        Email = email,
                        Username = Username?.Trim(),
                        NewPassword = Password,
                        EmailCultureName = _credentials.GetCultureName()
                    }, cancellationToken);
                if (!_isDisposed)
                {
                    ApplyRegistrationNotice(notice, email);
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                // Leaving this page aborts the channel; it does not roll back a server-side registration.
            }
            finally
            {
                if (!_isDisposed)
                {
                    IsLoading = false;
                    ClearPasswords();
                }
            }
        }

        private void ApplyRegistrationNotice(AccountCredentialResult notice, string email)
        {
            FeedbackResourceKey = ResolveRegistrationFeedback(notice?.Status);
            if (notice?.Status == ChallengeIssuedStatus)
            {
                if (HasValidRegistrationChallenge(notice))
                {
                    ShowVerification(notice, email);
                }
                else
                {
                    FeedbackResourceKey = UnconfirmedFeedbackKey;
                    _uiServices.Logger.Warning(InvalidResponseTemplate);
                }
            }
        }

        private static bool HasValidRegistrationChallenge(AccountCredentialResult notice)
        {
            return notice.ChallengeId != Guid.Empty && !string.IsNullOrWhiteSpace(notice.MaskedEmail) &&
                notice.MaskedEmail.Length <= AccountCredentialRules.MaximumEmailLength + MaskedEmailMarker.Length &&
                notice.MaskedEmail.Contains(MaskedEmailMarker) && notice.NextResendAllowedAtUtc.HasValue &&
                notice.NextResendAllowedAtUtc.Value > DateTime.MinValue;
        }

        private static string ResolveRegistrationFeedback(AccountCredentialClientStatus? status)
        {
            string feedback;
            switch (status)
            {
                case ChallengeIssuedStatus:
                case AccountCredentialClientStatus.InvalidInput:
                case AccountCredentialClientStatus.AccountUnavailable:
                case AccountCredentialClientStatus.RetryLater:
                case AccountCredentialClientStatus.ConnectionFailed:
                case AccountCredentialClientStatus.ConnectionTimeout:
                case AccountCredentialClientStatus.ClientConfigurationInvalid:
                    feedback = AccountCredentialFeedback.CreateResourceKey(status.Value);
                    break;
                default:
                    feedback = UnconfirmedFeedbackKey;
                    break;
            }
            return feedback;
        }

        private void ShowVerification(AccountCredentialResult notice, string email)
        {
            try
            {
                bool isVerified = _credentials.Dialogs.IsRegistrationVerified(
                    new AccountEmailChallengeContext(notice, email, true));
                if (isVerified && !_isDisposed)
                {
                    _uiServices.NavigationService.NavigateTo(ViewId.LoginPage);
                }
            }
            catch (AccountCredentialDialogException ex)
            {
                _uiServices.Logger.Warning(DialogFailureTemplate, ex.GetType().Name);
                FeedbackResourceKey = DialogUnavailableFeedbackKey;
            }
        }
    }
}
