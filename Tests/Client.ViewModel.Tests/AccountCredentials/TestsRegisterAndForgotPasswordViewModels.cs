using System;
using System.Threading;
using System.Threading.Tasks;
using Model.Services;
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
    public sealed class TestsRegisterAndForgotPasswordViewModels
    {
        private const string ValidEmail = "pilot@example.com";
        private const string PaddedValidEmail = "  pilot@example.com  ";
        private const string InvalidEmail = "invalid-email";
        private const string ValidUsername = "pilot_one";
        private const string ValidPassword = "StrongPassword1!";
        private const string MismatchedPassword = "DifferentPassword1!";
        private const string CultureName = "es-MX";
        private const string ExpectedChallengeFeedbackKey = "Credential_Message_ChallengeIssued";
        private const string ExpectedUnavailableFeedbackKey = "Credential_Error_AccountUnavailable";

        private INavigationService _navigationService;
        private IAccountCredentialClient _credentialClient;
        private IAccountCredentialDialogService _credentialDialogs;

        [SetUp]
        public void SetUp()
        {
            _navigationService = Substitute.For<INavigationService>();
            _credentialClient = Substitute.For<IAccountCredentialClient>();
            _credentialDialogs = Substitute.For<IAccountCredentialDialogService>();
        }

        [Test]
        public void SubmitCommand_ValidMatchingFields_CanExecuteReturnsTrue()
        {
            using RegisterViewModel viewModel = CreateRegisterViewModel();
            PopulateValidRegistration(viewModel);

            bool canSubmit = viewModel.SubmitCommand.CanExecute(null);

            Assert.That(canSubmit, Is.True);
        }

        [Test]
        public void SubmitCommand_MismatchedPasswordConfirm_CanExecuteReturnsFalse()
        {
            using RegisterViewModel viewModel = CreateRegisterViewModel();
            PopulateValidRegistration(viewModel);
            viewModel.PasswordConfirm = MismatchedPassword;

            bool canSubmit = viewModel.SubmitCommand.CanExecute(null);

            Assert.That(canSubmit, Is.False);
        }

        [Test]
        public void BackCommand_WithEnteredPasswords_ClearsPasswordsAndNavigatesBack()
        {
            using RegisterViewModel viewModel = CreateRegisterViewModel();
            PopulateValidRegistration(viewModel);
            bool hasNavigatedBack = false;
            _navigationService.When(nav => nav.GoBack()).Do(_ => hasNavigatedBack = true);

            viewModel.BackCommand.Execute(null);

            Assert.That(hasNavigatedBack && viewModel.Password == string.Empty &&
                viewModel.PasswordConfirm == string.Empty, Is.True);
        }

        [Test]
        public void SubmitCommand_ChallengeIssuedAndVerified_NavigatesToLoginAndClearsPasswords()
        {
            _credentialClient.ExecuteAsync(AccountCredentialOperation.RegisterPendingAccount,
                Arg.Any<AccountCredentialSubmission>(), Arg.Any<CancellationToken>())
                .Returns(Task.FromResult(new AccountCredentialResult
                {
                    Status = AccountCredentialClientStatus.ChallengeIssued,
                    ChallengeId = Guid.NewGuid(),
                    MaskedEmail = "pil***@example.com",
                    NextResendAllowedAtUtc = DateTime.UtcNow.AddMinutes(1)
                }));
            _credentialDialogs.IsRegistrationVerified(Arg.Any<AccountEmailChallengeContext>()).Returns(true);
            int navigatedViewId = ViewId.HomeScreen;
            _navigationService.When(nav => nav.NavigateTo(Arg.Any<int>()))
                .Do(callInfo => navigatedViewId = callInfo.Arg<int>());
            using RegisterViewModel viewModel = CreateRegisterViewModel();
            PopulateValidRegistration(viewModel);

            viewModel.SubmitCommand.Execute(null);

            Assert.That(viewModel.FeedbackResourceKey == ExpectedChallengeFeedbackKey &&
                navigatedViewId == ViewId.LoginPage && viewModel.Password == string.Empty, Is.True);
        }

        [Test]
        public void SubmitCommand_ChallengeIssuedAndVerificationCanceled_DoesNotNavigateToLogin()
        {
            _credentialClient.ExecuteAsync(AccountCredentialOperation.RegisterPendingAccount,
                Arg.Any<AccountCredentialSubmission>(), Arg.Any<CancellationToken>())
                .Returns(Task.FromResult(new AccountCredentialResult
                {
                    Status = AccountCredentialClientStatus.ChallengeIssued,
                    ChallengeId = Guid.NewGuid(),
                    MaskedEmail = "pil***@example.com",
                    NextResendAllowedAtUtc = DateTime.UtcNow.AddMinutes(1)
                }));
            _credentialDialogs.IsRegistrationVerified(Arg.Any<AccountEmailChallengeContext>()).Returns(false);
            bool hasNavigated = false;
            _navigationService.When(nav => nav.NavigateTo(Arg.Any<int>())).Do(_ => hasNavigated = true);
            using RegisterViewModel viewModel = CreateRegisterViewModel();
            PopulateValidRegistration(viewModel);

            viewModel.SubmitCommand.Execute(null);

            Assert.That(!hasNavigated && viewModel.FeedbackResourceKey == ExpectedChallengeFeedbackKey, Is.True);
        }

        [Test]
        public void SubmitCommand_NonChallengeStatus_UpdatesFeedbackWithoutOpeningVerificationDialog()
        {
            _credentialClient.ExecuteAsync(AccountCredentialOperation.RegisterPendingAccount,
                Arg.Any<AccountCredentialSubmission>(), Arg.Any<CancellationToken>())
                .Returns(Task.FromResult(new AccountCredentialResult
                {
                    Status = AccountCredentialClientStatus.AccountUnavailable
                }));
            bool hasOpenedDialog = false;
            _credentialDialogs.IsRegistrationVerified(Arg.Any<AccountEmailChallengeContext>()).Returns(true);
            _credentialDialogs.When(dialogs => dialogs.IsRegistrationVerified(Arg.Any<AccountEmailChallengeContext>()))
                .Do(_ => hasOpenedDialog = true);
            using RegisterViewModel viewModel = CreateRegisterViewModel();
            PopulateValidRegistration(viewModel);

            viewModel.SubmitCommand.Execute(null);

            Assert.That(!hasOpenedDialog && viewModel.FeedbackResourceKey == ExpectedUnavailableFeedbackKey, Is.True);
        }

        [Test]
        public void Dispose_RegisterViewModelWithValidInput_ClearsPasswordsAndDisablesSubmit()
        {
            RegisterViewModel viewModel = CreateRegisterViewModel();
            PopulateValidRegistration(viewModel);

            viewModel.Dispose();

            Assert.That(!viewModel.SubmitCommand.CanExecute(null) && viewModel.Password == string.Empty &&
                viewModel.PasswordConfirm == string.Empty, Is.True);
        }

        [Test]
        public void SendCommand_InvalidEmail_CanExecuteReturnsFalse()
        {
            using ForgotPasswordViewModel viewModel = CreateForgotPasswordViewModel();
            viewModel.Email = InvalidEmail;

            bool canSend = viewModel.SendCommand.CanExecute(null);

            Assert.That(canSend, Is.False);
        }

        [Test]
        public void SendCommand_ValidEmail_CanExecuteReturnsTrue()
        {
            using ForgotPasswordViewModel viewModel = CreateForgotPasswordViewModel();
            viewModel.Email = ValidEmail;

            bool canSend = viewModel.SendCommand.CanExecute(null);

            Assert.That(canSend, Is.True);
        }

        [Test]
        public void SendCommand_ChallengeIssued_ActivatesRecoveryChallengeAndRaisesEmailSubmitted()
        {
            var issuedNotice = new AccountCredentialResult
            {
                Status = AccountCredentialClientStatus.ChallengeIssued,
                ChallengeId = Guid.NewGuid(),
                MaskedEmail = "***ot@example.com",
                NextResendAllowedAtUtc = DateTime.UtcNow.AddMinutes(1)
            };
            _credentialClient.ExecuteAsync(AccountCredentialOperation.RequestPasswordRecovery,
                Arg.Any<AccountCredentialSubmission>(), Arg.Any<CancellationToken>())
                .Returns(Task.FromResult(issuedNotice));
            using ForgotPasswordViewModel viewModel = CreateForgotPasswordViewModel();
            viewModel.Email = PaddedValidEmail;
            AccountEmailChallengeContext submittedContext = null;
            viewModel.EmailSubmitted += (_, args) => submittedContext = args.ChallengeContext;

            viewModel.SendCommand.Execute(null);

            Assert.That(viewModel.IsRecoveryChallengeActive && !viewModel.IsEmailEntryVisible &&
                viewModel.FeedbackResourceKey == "Credential_Message_RecoveryRequested" &&
                submittedContext != null && submittedContext.Email == ValidEmail, Is.True);
        }

        [Test]
        public void SendCommand_NonChallengeStatus_UpdatesFeedbackWithoutActivatingChallenge()
        {
            var unavailableNotice = new AccountCredentialResult
            {
                Status = AccountCredentialClientStatus.AccountUnavailable
            };
            _credentialClient.ExecuteAsync(AccountCredentialOperation.RequestPasswordRecovery,
                Arg.Any<AccountCredentialSubmission>(), Arg.Any<CancellationToken>())
                .Returns(Task.FromResult(unavailableNotice));
            using ForgotPasswordViewModel viewModel = CreateForgotPasswordViewModel();
            viewModel.Email = ValidEmail;
            bool hasSubmitted = false;
            viewModel.EmailSubmitted += (_, __) => hasSubmitted = true;

            viewModel.SendCommand.Execute(null);

            Assert.That(!viewModel.IsRecoveryChallengeActive && viewModel.IsEmailEntryVisible &&
                !hasSubmitted && viewModel.FeedbackResourceKey == "Credential_Error_Unavailable", Is.True);
        }

        [Test]
        public void CloseCommand_ForgotPasswordViewModel_RaisesCloseRequested()
        {
            using ForgotPasswordViewModel viewModel = CreateForgotPasswordViewModel();
            bool hasRequestedClose = false;
            viewModel.CloseRequested += (_, __) => hasRequestedClose = true;

            viewModel.CloseCommand.Execute(null);

            Assert.That(hasRequestedClose, Is.True);
        }

        [Test]
        public void Dispose_ForgotPasswordViewModelWithValidEmail_DisablesSendCommand()
        {
            ForgotPasswordViewModel viewModel = CreateForgotPasswordViewModel();
            viewModel.Email = ValidEmail;

            viewModel.Dispose();

            Assert.That(viewModel.SendCommand.CanExecute(null), Is.False);
        }

        private RegisterViewModel CreateRegisterViewModel()
        {
            ViewModelUiContext uiServices = new ViewModelUiContext(_navigationService,
                Substitute.For<IDialogService>(), Substitute.For<ILoggerService>());
            return new RegisterViewModel(uiServices, CreateCredentialUiServices());
        }

        private ForgotPasswordViewModel CreateForgotPasswordViewModel()
        {
            return new ForgotPasswordViewModel(CreateCredentialUiServices());
        }

        private AccountCredentialUiContext CreateCredentialUiServices()
        {
            return new AccountCredentialUiContext
            {
                Client = _credentialClient,
                Dialogs = _credentialDialogs,
                GetCultureName = () => CultureName
            };
        }

        private static void PopulateValidRegistration(RegisterViewModel viewModel)
        {
            viewModel.Email = PaddedValidEmail;
            viewModel.Username = ValidUsername;
            viewModel.Password = ValidPassword;
            viewModel.PasswordConfirm = ValidPassword;
        }
    }
}
