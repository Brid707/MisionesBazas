using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using Model.AccountCredentialService;
using Model.GameServices;
using Model.Services;
using Model.Session;
using TrickTakingMissions.Logging.Abstractions.Ports;
using ViewModel.Base;
using ViewModel.Constants;
using ViewModel.Models;
using ViewModel.Services;

namespace ViewModel.ViewModels
{
    /// <summary>
    /// ViewModel for handling user login logic, decoupled from WPF UI controls and WCF transport.
    /// </summary>
    public sealed class LoginViewModel : ViewModelBase, IDisposable
    {
        private const int AccountBanCountdownIntervalSeconds = 1;
        private const string ChatStorageUnavailableReason = "ChatStorageUnavailable";
        private const string EmailVerificationRequiredReason = "EmailVerificationRequired";
        private const string InvalidLoginResponseKey = "Credential_Error_LoginResponseInvalid";
        private const string LogInvalidLoginResponse = "Login response did not contain a complete authenticated user.";
        private const string LogLoginSucceeded = "Login succeeded for UserId={UserId}.";
        private const string LogLoginRejectedWithBan = "Login rejected because account is banned ({BanType}).";
        private const string LogLoginRejected = "Login rejected with WarningCode={WarningCode}.";
        private const string LogForgotPasswordDialogError = "Error displaying forgot password dialog.";

        private readonly INavigationService _navigationService;
        private readonly IDialogService _dialogService;
        private readonly ILoggerService _logger;
        private readonly IChatModerationPresenter _chatModerationPresenter;
        private readonly IAuthenticationClient _authenticationClient;
        private readonly IUserSession _userSession;
        private readonly SynchronizationContext _loginSynchronizationContext;
        private readonly Stopwatch _accountBanElapsedTime = new Stopwatch();
        private Timer _accountBanCountdownTimer;
        private ChatAccountBanNotice _accountBanNotice;
        private string _accountBanFeedbackText;
        private bool _isLoginDisposed;

        private readonly AccountCredentialUiContext _accountCredentials;
        private readonly ICommand _resumeVerificationCommand;
        private string _submittedLoginEmail;
        private string _emailVerificationFeedbackKey = string.Empty;
        private string _email;
        private string _password;
        private bool _isLoading;

        /// <summary>
        /// Initializes a new instance of the <see cref="LoginViewModel"/> class.
        /// </summary>
        /// <param name="dependencies">Grouped UI, moderation, credential and authentication services.</param>
        public LoginViewModel(LoginViewModelDependencyContext dependencies)
        {
            _accountCredentials = dependencies.AccountCredentials;
            _resumeVerificationCommand = new AsyncRelayCommand(ResumeEmailVerificationAsync, CanExecuteLogin);
            _navigationService = dependencies.UiServices.NavigationService;
            _dialogService = dependencies.UiServices.DialogService;
            _logger = dependencies.UiServices.Logger;
            _chatModerationPresenter = dependencies.ChatModerationPresenter;
            _authenticationClient = dependencies.AuthenticationClient;
            _userSession = dependencies.UiServices.UserSession;
            _authenticationClient.LoginCompleted += OnLoginCompleted;
            _authenticationClient.ConnectionErrorOccurred += OnConnectionErrorOccurred;
            _loginSynchronizationContext = SynchronizationContext.Current;

            LoginCommand = new AsyncRelayCommand(ExecuteLoginAsync, CanExecuteLogin);
            BackCommand = new RelayCommand(ExecuteBack);
            ForgotPasswordCommand = new RelayCommand(ExecuteForgotPassword);
        }

        public string EmailVerificationFeedbackKey
        {
            get => _emailVerificationFeedbackKey;
            private set => SetProperty(ref _emailVerificationFeedbackKey, value);
        }

        public string AccountBanFeedbackText
        {
            get => _accountBanFeedbackText;
            private set => SetProperty(ref _accountBanFeedbackText, value);
        }

        /// <summary>
        /// Gets or sets the user email entered in the view.
        /// </summary>
        public string Email
        {
            get => _email;
            set => SetProperty(ref _email, value);
        }

        /// <summary>
        /// Gets or sets the user password.
        /// </summary>
        public string Password
        {
            get => _password;
            set => SetProperty(ref _password, value);
        }

        /// <summary>
        /// Indicates whether an authentication request is currently in progress.
        /// </summary>
        public bool IsLoading
        {
            get => _isLoading;
            private set
            {
                if (IsPropertyUpdated(ref _isLoading, value))
                {
                    NotifyAllCommandsCanExecuteChanged();
                    NotifyCommandCanExecuteChanged(_resumeVerificationCommand);
                }
            }
        }

        public ICommand LoginCommand { get; }

        public ICommand BackCommand { get; }

        public ICommand ForgotPasswordCommand { get; }

        /// <summary>
        /// Handles the authentication response dispatched by the login service callback.
        /// </summary>
        /// <param name="isSuccessful">Indicates whether credentials were authenticated successfully.</param>
        /// <param name="message">The outcome message provided by the server.</param>
        /// <param name="user">The authenticated user profile, or null if login failed.</param>
        public void ProcessLoginResult(bool isSuccessful, string message, User user)
        {
            IsLoading = false;

            if (isSuccessful && IsAuthenticatedUserValid(user))
            {
                _userSession.SetUser(new UserSessionData
                {
                    IdUser = user.IdUser,
                    Username = user.Username,
                    Email = user.Email,
                    AccountSessionToken = user.AccountSessionToken
                });
                _logger.Information(LogLoginSucceeded, user.IdUser);
                _navigationService.NavigateTo(ViewId.GameMenu);
            }
            else if (isSuccessful)
            {
                _logger.Warning(LogInvalidLoginResponse);
                EmailVerificationFeedbackKey = InvalidLoginResponseKey;
                _dialogService.ShowError(MessageCode.LoginResponseInvalid);
            }
            else
            {
                ProcessLoginRejection(message, user?.ChatAccountBanNotice);
            }
        }

        public void Dispose()
        {
            _isLoginDisposed = true;
            _accountBanCountdownTimer?.Dispose();
            _authenticationClient.LoginCompleted -= OnLoginCompleted;
            _authenticationClient.ConnectionErrorOccurred -= OnConnectionErrorOccurred;
            _authenticationClient.Dispose();
        }

        private static bool IsAuthenticatedUserValid(User user)
        {
            return user != null && user.IdUser > 0 && !string.IsNullOrWhiteSpace(user.Username) &&
                !string.IsNullOrWhiteSpace(user.AccountSessionToken);
        }

        private void ProcessLoginRejection(string rejectionReason, ChatAccountBanNotice accountBanNotice)
        {
            if (rejectionReason == EmailVerificationRequiredReason)
            {
                RequestEmailVerification();
            }
            else if (accountBanNotice != null)
            {
                _logger.Warning(LogLoginRejectedWithBan, accountBanNotice.ChatAccountBanType);
                _accountBanNotice = accountBanNotice;
                _accountBanElapsedTime.Restart();
                UpdateAccountBanCountdown();
                _accountBanCountdownTimer?.Dispose();
                if (accountBanNotice.ChatAccountBanType == ChatAccountBanType.Temporary)
                {
                    _accountBanCountdownTimer = new Timer(OnAccountBanCountdownTick, null,
                        TimeSpan.FromSeconds(AccountBanCountdownIntervalSeconds),
                        TimeSpan.FromSeconds(AccountBanCountdownIntervalSeconds));
                }
                else if (accountBanNotice.ChatAccountBanType == ChatAccountBanType.Permanent)
                {
                    _chatModerationPresenter.ShowChatAccountBan(accountBanNotice);
                }
            }
            else
            {
                int loginWarningCode = MessageCode.InvalidCredentials;
                if (rejectionReason == ChatStorageUnavailableReason)
                {
                    loginWarningCode = MessageCode.ChatStorageUnavailable;
                }

                _logger.Warning(LogLoginRejected, loginWarningCode);
                _dialogService.ShowWarning(loginWarningCode);
            }
        }

        private void RequestEmailVerification()
        {
            if (_loginSynchronizationContext != null)
            {
                // Return the duplex callback before displaying a modal verification window.
                _loginSynchronizationContext.Post(_ => ExecuteEmailVerificationRequest(), null);
            }
            else
            {
                ExecuteEmailVerificationRequest();
            }
        }

        private void ExecuteEmailVerificationRequest()
        {
            if (!_isLoginDisposed && _resumeVerificationCommand.CanExecute(null))
            {
                _resumeVerificationCommand.Execute(null);
            }
        }

        private async Task ResumeEmailVerificationAsync()
        {
            IsLoading = true;
            EmailVerificationFeedbackKey = AccountCredentialFeedback.RegistrationPendingKey;
            try
            {
                AccountCredentialResult notice = await _accountCredentials.Client.ExecuteAsync(
                    AccountCredentialOperation.RequestRegistrationVerification, new AccountCredentialSubmission
                    {
                        Email = _submittedLoginEmail ?? Email?.Trim(),
                        EmailCultureName = _accountCredentials.GetCultureName()
                    });
                if (!_isLoginDisposed)
                {
                    ApplyEmailVerificationNotice(notice);
                }
            }
            finally
            {
                IsLoading = false;
            }
        }

        private void ApplyEmailVerificationNotice(AccountCredentialResult notice)
        {
            EmailVerificationFeedbackKey = AccountCredentialFeedback.CreateResourceKey(notice.Status);
            if (notice.Status == AccountCredentialClientStatus.ChallengeIssued)
            {
                bool isVerified = _accountCredentials.Dialogs.IsRegistrationVerified(
                    new AccountEmailChallengeContext(notice, _submittedLoginEmail ?? Email?.Trim(), true));
                EmailVerificationFeedbackKey = isVerified
                    ? AccountCredentialFeedback.EmailVerifiedKey
                    : AccountCredentialFeedback.RegistrationPendingKey;
            }
        }

        private void OnAccountBanCountdownTick(object countdownTimerState)
        {
            if (_loginSynchronizationContext != null)
            {
                _loginSynchronizationContext.Post(_ => UpdateAccountBanCountdown(), null);
            }
            else
            {
                UpdateAccountBanCountdown();
            }
        }

        private void UpdateAccountBanCountdown()
        {
            if (!_isLoginDisposed && _accountBanNotice != null)
            {
                AccountBanFeedbackText = _chatModerationPresenter.FormatAccountBan(new ChatAccountBanNotice
                {
                    ChatAccountBanType = _accountBanNotice.ChatAccountBanType,
                    ChatAccountBanEndsAtUtc = _accountBanNotice.ChatAccountBanEndsAtUtc,
                    EvaluatedAtUtc = _accountBanNotice.EvaluatedAtUtc + _accountBanElapsedTime.Elapsed
                });
                if (_accountBanNotice.ChatAccountBanEndsAtUtc <=
                    _accountBanNotice.EvaluatedAtUtc + _accountBanElapsedTime.Elapsed)
                {
                    _accountBanCountdownTimer?.Dispose();
                }
            }
        }

        private bool CanExecuteLogin()
        {
            return !_isLoginDisposed && !IsLoading;
        }

        private async Task ExecuteLoginAsync()
        {
            string email = Email?.Trim() ?? string.Empty;
            string password = Password ?? string.Empty;

            if (CanExecuteLogin() && IsLoginInputValid(email, password))
            {
                IsLoading = true;
                _submittedLoginEmail = email;
                EmailVerificationFeedbackKey = string.Empty;
                _accountBanCountdownTimer?.Dispose();
                AccountBanFeedbackText = string.Empty;
                try
                {
                    await _authenticationClient.IsLoginAnsweredAsync(email, password);
                }
                finally
                {
                    if (!_isLoginDisposed)
                    {
                        IsLoading = false;
                    }
                }
            }
        }

        private void OnLoginCompleted(object sender, LoginCompletedEventArgs eventArgs)
        {
            if (!_isLoginDisposed && eventArgs != null)
            {
                ProcessLoginResult(eventArgs.IsSuccessful, eventArgs.Message, eventArgs.User);
            }
        }

        private void OnConnectionErrorOccurred(object sender, ConnectionErrorEventArgs eventArgs)
        {
            if (!_isLoginDisposed && eventArgs != null)
            {
                IsLoading = false;
                EmailVerificationFeedbackKey = AccountCredentialFeedback.CreateResourceKey(
                    ResolveFailureStatus(eventArgs.ErrorType));
                _dialogService.ShowError(ResolveConnectionErrorCode(eventArgs.ErrorType));
            }
        }

        private static int ResolveConnectionErrorCode(AuthenticationErrorType errorType)
        {
            int messageCode;
            switch (errorType)
            {
                case AuthenticationErrorType.Timeout:
                    messageCode = MessageCode.RequestTimeout;
                    break;
                case AuthenticationErrorType.ClientConfigurationInvalid:
                    messageCode = MessageCode.ClientConfigurationInvalid;
                    break;
                default:
                    messageCode = MessageCode.ConnectionFailed;
                    break;
            }

            return messageCode;
        }

        private static AccountCredentialClientStatus ResolveFailureStatus(AuthenticationErrorType errorType)
        {
            AccountCredentialClientStatus status;
            switch (errorType)
            {
                case AuthenticationErrorType.Timeout:
                    status = AccountCredentialClientStatus.ConnectionTimeout;
                    break;
                case AuthenticationErrorType.ClientConfigurationInvalid:
                    status = AccountCredentialClientStatus.ClientConfigurationInvalid;
                    break;
                default:
                    status = AccountCredentialClientStatus.ConnectionFailed;
                    break;
            }

            return status;
        }

        private bool IsLoginInputValid(string email, string password)
        {
            bool isValid = false;

            if (string.IsNullOrWhiteSpace(email))
            {
                _dialogService.ShowWarning(MessageCode.EmptyEmail);
            }
            else if (string.IsNullOrEmpty(password))
            {
                _dialogService.ShowWarning(MessageCode.EmptyPassword);
            }
            else
            {
                isValid = true;
            }

            return isValid;
        }

        private void ExecuteBack()
        {
            _navigationService.GoBack();
        }

        private void ExecuteForgotPassword()
        {
            try
            {
                _navigationService.ShowDialog(ViewId.ForgotPasswordDialog);
            }
            catch (InvalidOperationException ex)
            {
                _logger.Error(ex, LogForgotPasswordDialogError);
                _dialogService.ShowError(MessageCode.UnexpectedError);
            }
        }
    }
}
