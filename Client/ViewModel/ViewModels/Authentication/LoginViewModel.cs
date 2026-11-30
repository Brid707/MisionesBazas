using System.Diagnostics;
using System.ServiceModel;
using System.Threading.Tasks;
using System.Threading;
using System.Windows.Input;
using System;

using Model.AccountCredentialService;
using Model.GameServices;
using Model.Security;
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
    /// ViewModel for handling user login logic, decoupled from WPF UI controls.
    /// Implements <see cref="IUserLoginCallback"/> to receive asynchronous authentication responses from WCF.
    /// </summary>
    public sealed class LoginViewModel : ViewModelBase, IUserLoginCallback, IDisposable
    {
        private const int AccountBanCountdownIntervalSeconds = 1;
        private const string ChatStorageUnavailableReason = "ChatStorageUnavailable";
        private const string LoginEndpointConfigurationName = "NetTcpBinding_IUserLogin";
        private const string LogLoginSucceeded = "Login succeeded for UserId={UserId}.";
        private const string LogLoginRejectedWithBan = "Login rejected because account is banned ({BanType}).";
        private const string LogLoginRejected = "Login rejected with WarningCode={WarningCode}.";
        private const string LogForgotPasswordDialogError = "Error displaying forgot password dialog.";

        private readonly INavigationService _navigationService;
        private readonly IDialogService _dialogService;
        private readonly ILoggerService _logger;
        private readonly IChatModerationPresenter _chatModerationPresenter;
        private readonly SynchronizationContext _loginSynchronizationContext;
        private readonly Stopwatch _accountBanElapsedTime = new Stopwatch();
        private Timer _accountBanCountdownTimer;
        private ChatAccountBanNotice _accountBanNotice;
        private string _accountBanFeedbackText;
        private UserLoginClient _loginServiceClient;
        private bool _isLoginDisposed;

        private readonly AccountCredentialUiServices _accountCredentials;
        private readonly ICommand _resumeVerificationCommand;
        private string _submittedLoginEmail;
        private string _emailVerificationFeedbackKey = string.Empty;
        private string _email;
        private string _password;
        private bool _isLoading;

        /// <summary>
        /// Initializes a new instance of the <see cref="LoginViewModel"/> class with the required UI services.
        /// </summary>
        /// <param name="uiServices">Grouped navigation, dialog and logging services.</param>
        /// <param name="chatModerationPresenter">Formats private account restrictions in the selected language.</param>
        public LoginViewModel(ViewModelUiServices uiServices, IChatModerationPresenter chatModerationPresenter,
            AccountCredentialUiServices accountCredentials)
        {
            _accountCredentials = accountCredentials;
            _resumeVerificationCommand = new AsyncRelayCommand(ResumeEmailVerificationAsync, CanExecuteLogin);
            _navigationService = uiServices.NavigationService;
            _dialogService = uiServices.DialogService;
            _logger = uiServices.Logger;
            _chatModerationPresenter = chatModerationPresenter;
            _loginSynchronizationContext = SynchronizationContext.Current;

            LoginCommand = new RelayCommand(ExecuteLogin, CanExecuteLogin);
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
            set
            {
                if (SetProperty(ref _isLoading, value))
                {
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        /// <summary>
        /// Gets the command that initiates the authentication process.
        /// </summary>
        public ICommand LoginCommand { get; }

        /// <summary>
        /// Gets the command that navigates back to the home screen or closes the modal window.
        /// </summary>
        public ICommand BackCommand { get; }

        /// <summary>
        /// Gets the command that displays the password recovery dialog.
        /// </summary>
        public ICommand ForgotPasswordCommand { get; }

        /// <summary>
        /// Handles the authentication response dispatched by the login service callback.
        /// </summary>
        /// <param name="isSuccessful">Indicates whether credentials were authenticated successfully.</param>
        /// <param name="message">The outcome message provided by the server.</param>
        /// <param name="user">The authenticated user profile, or null if login failed.</param>
        public void LoginResult(bool isSuccessful, string message, User user)
        {
            IsLoading = false;

            if (isSuccessful)
            {
                if (user != null)
                {
                    UserSession.Current.SetUser(new UserSessionData
                    {
                        IdUser = user.IdUser,
                        Username = user.Username,
                        Email = user.Email,
                        AccountSessionToken = user.AccountSessionToken
                    });
                    _logger.Information(LogLoginSucceeded, user.IdUser);
                }

                _navigationService.NavigateTo(ViewId.GameMenu);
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
            _loginServiceClient?.Abort();
        }

        private void ProcessLoginRejection(string rejectionReason, ChatAccountBanNotice accountBanNotice)
        {
            if (rejectionReason == "EmailVerificationRequired")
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
            EmailVerificationFeedbackKey = "Credential_RegistrationPending";
            try
            {
                AccountCredentialNotice notice = await _accountCredentials.Client.ExecuteAsync(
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

        private void ApplyEmailVerificationNotice(AccountCredentialNotice notice)
        {
            EmailVerificationFeedbackKey = "Credential_" + notice.Status;
            if (notice.Status == "ChallengeIssued")
            {
                bool isVerified = _accountCredentials.Dialogs.VerifyRegistration(new AccountEmailChallengeContext(
                    notice, _submittedLoginEmail ?? Email?.Trim(), true));
                EmailVerificationFeedbackKey = isVerified ? "Credential_EmailVerified"
                    : "Credential_RegistrationPending";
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
            return !IsLoading;
        }

        private void ExecuteLogin()
        {
            string email = Email?.Trim() ?? string.Empty;
            string password = Password ?? string.Empty;

            if (IsLoginInputValid(email, password))
            {
                string stage = "Configuration";
                try
                {
                    IsLoading = true;
                    _submittedLoginEmail = email;
                    EmailVerificationFeedbackKey = string.Empty;
                    string passwordHash = PasswordHasher.ComputeSha256Hash(password);
                    InstanceContext context = new InstanceContext(this);
                    _accountBanCountdownTimer?.Dispose();
                    AccountBanFeedbackText = string.Empty;
                    _loginServiceClient?.Abort();
                    EndpointAddress endpointAddress = new EndpointAddress(
                        ServerEndpointConfig.BuildServiceUri(ServerEndpointConfig.UserLoginServicePath));
                    _loginServiceClient = new UserLoginClient(context, LoginEndpointConfigurationName,
                        endpointAddress);
                    stage = "ChannelOpening";
                    _loginServiceClient.Open();
                    stage = "Submitted";
                    _loginServiceClient.Login(email, passwordHash);
                }
                catch (EndpointNotFoundException)
                {
                    HandleLoginFailure("ConnectionFailed", "Connection", stage);
                }
                catch (TimeoutException)
                {
                    HandleLoginFailure("ConnectionTimeout", "Timeout", stage);
                }
                catch (CommunicationException)
                {
                    HandleLoginFailure("ConnectionFailed", "CommunicationOrSecurity", stage);
                }
                catch (System.Configuration.ConfigurationErrorsException)
                {
                    HandleLoginFailure("ClientConfigurationInvalid", "Configuration", stage);
                }
                catch (ArgumentException)
                {
                    HandleLoginFailure("ClientConfigurationInvalid", "Configuration", stage);
                }
                catch (InvalidOperationException)
                {
                    HandleLoginFailure(stage == "Configuration" ? "ClientConfigurationInvalid" : "ConnectionFailed",
                        "ConfigurationOrChannelState", stage);
                }
            }
        }

        private void HandleLoginFailure(string status, string category, string stage)
        {
            IsLoading = false;
            _loginServiceClient?.Abort();
            _logger.Warning("Login request failed: {FailureCategory}, {Operation}, {Stage}.",
                category, "Login", stage);
            EmailVerificationFeedbackKey = "Credential_" + status;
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
            }
        }
    }
}
