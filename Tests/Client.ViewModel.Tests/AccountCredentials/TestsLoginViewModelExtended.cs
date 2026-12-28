using System;
using System.Threading;
using System.Threading.Tasks;
using Model.AccountCredentialService;
using Model.GameServices;
using Model.Services;
using Model.Session;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions.Ports;
using ViewModel.Constants;
using ViewModel.Models;
using ViewModel.Services;
using ViewModel.ViewModels;

namespace Client.ViewModel.Tests.AccountCredentials
{
    [TestFixture]
    public sealed class TestsLoginViewModelExtended
    {
        private const string ValidEmail = "pilot@example.com";
        private const string PaddedEmail = "  pilot@example.com  ";
        private const string ValidPassword = "StrongPassword123!";
        private const string Username = "pilot_one";
        private const string SessionToken = "session-token-01";
        private const string CultureName = "es-MX";
        private const string EmailVerificationRequiredReason = "EmailVerificationRequired";
        private const string ChatStorageUnavailableReason = "ChatStorageUnavailable";
        private const string InvalidCredentialsReason = "Invalid credentials";
        private const string ChallengeIssuedStatus = "ChallengeIssued";
        private const string VerificationRateLimitedStatus = "RateLimited";
        private const string ExpectedVerifiedKey = "Credential_Message_EmailVerified";
        private const string ExpectedPendingKey = "Credential_Message_RegistrationPending";
        private const string ExpectedRateLimitedKey = "Credential_Error_RateLimited";
        private const string FormattedBanMessage = "Account temporarily suspended";
        private const string DialogFailureMessage = "Forgot password dialog failed";

        private const int AuthenticatedUserId = 55;
        private const int TemporaryBanMinutes = 15;
        private const int ZeroValue = 0;
        private const int SingleCount = 1;

        private INavigationService _navigationService;
        private IDialogService _dialogService;
        private ILoggerService _logger;
        private IUserSession _userSession;
        private IChatModerationPresenter _chatModerationPresenter;
        private IAuthenticationClient _authenticationClient;
        private IAccountCredentialClient _credentialClient;
        private IAccountCredentialDialogService _credentialDialogs;
        private int _shownWarningCode;
        private int _navigatedViewId;
        private int _shownDialogViewId;
        private int _goBackCalls;
        private int _errorLogCalls;
        private string _submittedEmail;
        private UserSessionData _storedSession;

        [SetUp]
        public void SetUp()
        {
            _navigationService = Substitute.For<INavigationService>();
            _dialogService = Substitute.For<IDialogService>();
            _logger = Substitute.For<ILoggerService>();
            _userSession = Substitute.For<IUserSession>();
            _chatModerationPresenter = Substitute.For<IChatModerationPresenter>();
            _authenticationClient = Substitute.For<IAuthenticationClient>();
            _credentialClient = Substitute.For<IAccountCredentialClient>();
            _credentialDialogs = Substitute.For<IAccountCredentialDialogService>();

            _shownWarningCode = ZeroValue;
            _navigatedViewId = ZeroValue;
            _shownDialogViewId = ZeroValue;
            _goBackCalls = ZeroValue;
            _errorLogCalls = ZeroValue;
            _submittedEmail = null;
            _storedSession = null;

            _dialogService.When(service => service.ShowWarning(Arg.Any<int>()))
                .Do(callInfo => _shownWarningCode = callInfo.Arg<int>());
            _navigationService.When(service => service.NavigateTo(Arg.Any<int>()))
                .Do(callInfo => _navigatedViewId = callInfo.Arg<int>());
            _navigationService.When(service => service.ShowDialog(Arg.Any<int>()))
                .Do(callInfo => _shownDialogViewId = callInfo.Arg<int>());
            _navigationService.When(service => service.GoBack())
                .Do(_ => _goBackCalls++);
            _userSession.When(session => session.SetUser(Arg.Any<UserSessionData>()))
                .Do(callInfo => _storedSession = callInfo.Arg<UserSessionData>());
            _logger.When(logger => logger.Error(Arg.Any<Exception>(), Arg.Any<string>()))
                .Do(_ => _errorLogCalls++);
        }

        [Test]
        [Apartment(ApartmentState.STA)]
        public void LoginCommand_EmptyEmail_ShowsEmptyEmailWarning()
        {
            using (LoginViewModel viewModel = CreateViewModel())
            {
                viewModel.Email = string.Empty;
                viewModel.Password = ValidPassword;

                viewModel.LoginCommand.Execute(null);

                Assert.That(_shownWarningCode, Is.EqualTo(MessageCode.EmptyEmail));
            }
        }

        [Test]
        [Apartment(ApartmentState.STA)]
        public void LoginCommand_EmptyPassword_ShowsEmptyPasswordWarning()
        {
            using (LoginViewModel viewModel = CreateViewModel())
            {
                viewModel.Email = ValidEmail;
                viewModel.Password = string.Empty;

                viewModel.LoginCommand.Execute(null);

                Assert.That(_shownWarningCode, Is.EqualTo(MessageCode.EmptyPassword));
            }
        }

        [Test]
        [Apartment(ApartmentState.STA)]
        public void LoginCommand_ValidPaddedEmail_SubmitsTrimmedCredentials()
        {
            _authenticationClient.IsLoginAnsweredAsync(Arg.Any<string>(), Arg.Any<string>()).Returns(callInfo =>
            {
                _submittedEmail = callInfo.ArgAt<string>(ZeroValue);
                return Task.FromResult(true);
            });

            using (LoginViewModel viewModel = CreateViewModel())
            {
                viewModel.Email = PaddedEmail;
                viewModel.Password = ValidPassword;

                viewModel.LoginCommand.Execute(null);

                Assert.That(_submittedEmail, Is.EqualTo(ValidEmail));
            }
        }

        [Test]
        [Apartment(ApartmentState.STA)]
        public void LoginCommand_SubmitLoginReturnsFalse_ResetsLoadingState()
        {
            _authenticationClient.IsLoginAnsweredAsync(ValidEmail, ValidPassword).Returns(Task.FromResult(false));

            using (LoginViewModel viewModel = CreateViewModel())
            {
                viewModel.Email = ValidEmail;
                viewModel.Password = ValidPassword;

                viewModel.LoginCommand.Execute(null);

                Assert.That(viewModel.IsLoading, Is.False);
            }
        }

        [Test]
        [Apartment(ApartmentState.STA)]
        public void LoginResult_SucceededWithUser_StoresSessionData()
        {
            User authenticatedUser = CreateAuthenticatedUser();

            using (LoginViewModel viewModel = CreateViewModel())
            {
                viewModel.ProcessLoginResult(true, string.Empty, authenticatedUser);
                bool hasMatchingUser = _storedSession != null &&
                    _storedSession.IdUser == AuthenticatedUserId &&
                    _storedSession.Username == Username &&
                    _storedSession.AccountSessionToken == SessionToken;

                Assert.That(hasMatchingUser, Is.True);
            }
        }

        [Test]
        [Apartment(ApartmentState.STA)]
        public void LoginResult_Succeeded_NavigatesToGameMenu()
        {
            using (LoginViewModel viewModel = CreateViewModel())
            {
                viewModel.ProcessLoginResult(true, string.Empty, CreateAuthenticatedUser());

                Assert.That(_navigatedViewId, Is.EqualTo(ViewId.GameMenu));
            }
        }

        [Test]
        [Apartment(ApartmentState.STA)]
        public void LoginResult_InvalidCredentials_ShowsInvalidCredentialsWarning()
        {
            using (LoginViewModel viewModel = CreateViewModel())
            {
                viewModel.ProcessLoginResult(false, InvalidCredentialsReason, null);

                Assert.That(_shownWarningCode, Is.EqualTo(MessageCode.InvalidCredentials));
            }
        }

        [Test]
        [Apartment(ApartmentState.STA)]
        public void LoginResult_ChatStorageUnavailable_ShowsStorageUnavailableWarning()
        {
            using (LoginViewModel viewModel = CreateViewModel())
            {
                viewModel.ProcessLoginResult(false, ChatStorageUnavailableReason, null);

                Assert.That(_shownWarningCode, Is.EqualTo(MessageCode.ChatStorageUnavailable));
            }
        }

        [Test]
        [Apartment(ApartmentState.STA)]
        public void LoginResult_PermanentBanNotice_SetsFormattedBanFeedbackText()
        {
            _chatModerationPresenter.FormatAccountBan(Arg.Any<ChatAccountBanNotice>())
                .Returns(FormattedBanMessage);
            User bannedUser = new User
            {
                ChatAccountBanNotice = new ChatAccountBanNotice
                {
                    ChatAccountBanType = ChatAccountBanType.Permanent,
                    EvaluatedAtUtc = DateTime.UtcNow
                }
            };

            using (LoginViewModel viewModel = CreateViewModel())
            {
                viewModel.ProcessLoginResult(false, string.Empty, bannedUser);

                Assert.That(viewModel.AccountBanFeedbackText, Is.EqualTo(FormattedBanMessage));
            }
        }

        [Test]
        [Apartment(ApartmentState.STA)]
        public void LoginResult_TemporaryBanNotice_FormatsAccountBanFeedback()
        {
            _chatModerationPresenter.FormatAccountBan(Arg.Any<ChatAccountBanNotice>())
                .Returns(FormattedBanMessage);
            DateTime nowUtc = DateTime.UtcNow;
            User bannedUser = new User
            {
                ChatAccountBanNotice = new ChatAccountBanNotice
                {
                    ChatAccountBanType = ChatAccountBanType.Temporary,
                    EvaluatedAtUtc = nowUtc,
                    ChatAccountBanEndsAtUtc = nowUtc.AddMinutes(TemporaryBanMinutes)
                }
            };

            using (LoginViewModel viewModel = CreateViewModel())
            {
                viewModel.ProcessLoginResult(false, string.Empty, bannedUser);

                Assert.That(viewModel.AccountBanFeedbackText, Is.EqualTo(FormattedBanMessage));
            }
        }

        [Test]
        public void LoginResult_EmailVerificationRequiredAndVerified_SetsEmailVerifiedFeedbackKey()
        {
            var notice = new AccountCredentialNotice
            {
                Status = ChallengeIssuedStatus
            };
            _credentialClient.ExecuteAsync(
                AccountCredentialOperation.RequestRegistrationVerification,
                Arg.Any<AccountCredentialSubmission>())
                .Returns(Task.FromResult(notice));
            _credentialDialogs.IsRegistrationVerified(Arg.Any<AccountEmailChallengeContext>()).Returns(true);

            using (LoginViewModel viewModel = CreateViewModel())
            {
                viewModel.Email = ValidEmail;

                viewModel.ProcessLoginResult(false, EmailVerificationRequiredReason, null);

                Assert.That(viewModel.EmailVerificationFeedbackKey, Is.EqualTo(ExpectedVerifiedKey));
            }
        }

        [Test]
        public void LoginResult_EmailVerificationRequiredAndCancelled_SetsRegistrationPendingFeedbackKey()
        {
            var notice = new AccountCredentialNotice
            {
                Status = ChallengeIssuedStatus
            };
            _credentialClient.ExecuteAsync(
                AccountCredentialOperation.RequestRegistrationVerification,
                Arg.Any<AccountCredentialSubmission>())
                .Returns(Task.FromResult(notice));
            _credentialDialogs.IsRegistrationVerified(Arg.Any<AccountEmailChallengeContext>()).Returns(false);

            using (LoginViewModel viewModel = CreateViewModel())
            {
                viewModel.Email = ValidEmail;

                viewModel.ProcessLoginResult(false, EmailVerificationRequiredReason, null);

                Assert.That(viewModel.EmailVerificationFeedbackKey, Is.EqualTo(ExpectedPendingKey));
            }
        }

        [Test]
        public void LoginResult_EmailVerificationNonChallengeStatus_SetsPrefixedStatusFeedbackKey()
        {
            var notice = new AccountCredentialNotice
            {
                Status = VerificationRateLimitedStatus
            };
            _credentialClient.ExecuteAsync(
                AccountCredentialOperation.RequestRegistrationVerification,
                Arg.Any<AccountCredentialSubmission>())
                .Returns(Task.FromResult(notice));

            using (LoginViewModel viewModel = CreateViewModel())
            {
                viewModel.Email = ValidEmail;

                viewModel.ProcessLoginResult(false, EmailVerificationRequiredReason, null);

                Assert.That(viewModel.EmailVerificationFeedbackKey, Is.EqualTo(ExpectedRateLimitedKey));
            }
        }

        [Test]
        [Apartment(ApartmentState.STA)]
        public void LoginCompletedEvent_ActiveViewModel_NavigatesOnSuccess()
        {
            using (LoginViewModel viewModel = CreateViewModel())
            {
                _authenticationClient.LoginCompleted += Raise.EventWith(
                    new LoginCompletedEventArgs(true, string.Empty, CreateAuthenticatedUser()));

                Assert.That(_navigatedViewId, Is.EqualTo(ViewId.GameMenu));
            }
        }

        [Test]
        [Apartment(ApartmentState.STA)]
        public void BackCommand_Executed_NavigatesBack()
        {
            using (LoginViewModel viewModel = CreateViewModel())
            {
                viewModel.BackCommand.Execute(null);

                Assert.That(_goBackCalls, Is.EqualTo(SingleCount));
            }
        }

        [Test]
        [Apartment(ApartmentState.STA)]
        public void ForgotPasswordCommand_Executed_OpensForgotPasswordDialog()
        {
            using (LoginViewModel viewModel = CreateViewModel())
            {
                viewModel.ForgotPasswordCommand.Execute(null);

                Assert.That(_shownDialogViewId, Is.EqualTo(ViewId.ForgotPasswordDialog));
            }
        }

        [Test]
        [Apartment(ApartmentState.STA)]
        public void ForgotPasswordCommand_DialogThrowsInvalidOperation_LogsError()
        {
            _navigationService.When(service => service.ShowDialog(ViewId.ForgotPasswordDialog))
                .Do(_ => throw new InvalidOperationException(DialogFailureMessage));

            using (LoginViewModel viewModel = CreateViewModel())
            {
                viewModel.ForgotPasswordCommand.Execute(null);

                Assert.That(_errorLogCalls, Is.EqualTo(SingleCount));
            }
        }

        [Test]
        [Apartment(ApartmentState.STA)]
        public void LoginResult_SuccessWithoutUser_DoesNotOpenMenu()
        {
            using (LoginViewModel viewModel = CreateViewModel())
            {
                viewModel.ProcessLoginResult(true, string.Empty, null);

                Assert.That(_navigatedViewId, Is.EqualTo(ZeroValue));
            }
        }

        [TestCase(0, SessionToken)]
        [TestCase(AuthenticatedUserId, null)]
        [TestCase(AuthenticatedUserId, " ")]
        [Apartment(ApartmentState.STA)]
        public void LoginResult_IncompleteSession_DoesNotStoreUser(int userId, string sessionToken)
        {
            User incompleteUser = CreateAuthenticatedUser();
            incompleteUser.IdUser = userId;
            incompleteUser.AccountSessionToken = sessionToken;
            using (LoginViewModel viewModel = CreateViewModel())
            {
                viewModel.ProcessLoginResult(true, string.Empty, incompleteUser);

                Assert.That(_storedSession, Is.Null);
            }
        }

        [Test]
        [Apartment(ApartmentState.STA)]
        public void LoginResult_IncompleteSession_ShowsResponseWarning()
        {
            using (LoginViewModel viewModel = CreateViewModel())
            {
                viewModel.ProcessLoginResult(true, string.Empty, null);

                Assert.That(viewModel.EmailVerificationFeedbackKey,
                    Is.EqualTo("Credential_Error_LoginResponseInvalid"));
            }
        }

        [Test]
        [Apartment(ApartmentState.STA)]
        public void LoginCommand_RequestIsPending_DisablesLogin()
        {
            var completion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            _authenticationClient.IsLoginAnsweredAsync(ValidEmail, ValidPassword).Returns(completion.Task);
            using (LoginViewModel viewModel = CreateViewModel())
            {
                viewModel.Email = ValidEmail;
                viewModel.Password = ValidPassword;

                viewModel.LoginCommand.Execute(null);

                Assert.That(viewModel.LoginCommand.CanExecute(null), Is.False);
                completion.TrySetResult(false);
            }
        }

        private LoginViewModel CreateViewModel()
        {
            ViewModelUiContext uiServices = new ViewModelUiContext(_navigationService, _dialogService, _logger)
            {
                UserSession = _userSession
            };
            LoginViewModelDependencyContext dependencies = new LoginViewModelDependencyContext
            {
                UiServices = uiServices,
                ChatModerationPresenter = _chatModerationPresenter,
                AccountCredentials = new AccountCredentialUiContext
                {
                    Client = _credentialClient,
                    Dialogs = _credentialDialogs,
                    UserSession = _userSession,
                    GetCultureName = () => CultureName
                },
                AuthenticationClient = _authenticationClient
            };

            return new LoginViewModel(dependencies);
        }

        private static User CreateAuthenticatedUser()
        {
            return new User
            {
                IdUser = AuthenticatedUserId,
                Username = Username,
                Email = ValidEmail,
                AccountSessionToken = SessionToken
            };
        }
    }
}
