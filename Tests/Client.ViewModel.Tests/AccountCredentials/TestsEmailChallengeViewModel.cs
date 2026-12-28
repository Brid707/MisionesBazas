using System;
using System.Threading;
using System.Threading.Tasks;
using Model.AccountCredentialService;
using Model.Services;
using NSubstitute;
using NUnit.Framework;
using ViewModel.Models;
using ViewModel.Services;
using ViewModel.ViewModels;

namespace Client.ViewModel.Tests
{
    [TestFixture]
    public sealed class TestsEmailChallengeViewModel
    {
        private const string InvalidCodeStatus = "InvalidCode";
        private const string CodeExpiredStatus = "CodeExpired";
        private const string CodeUnavailableStatus = "CodeUnavailable";
        private const string AttemptsExceededStatus = "AttemptsExceeded";
        private const string UnavailableStatus = "Unavailable";
        private const string ConnectionFailedStatus = "ConnectionFailed";
        private const string ConnectionTimeoutStatus = "ConnectionTimeout";
        private const string ClientConfigurationInvalidStatus = "ClientConfigurationInvalid";
        private const string CodeConfirmedStatus = "CodeConfirmed";
        private const string ChallengeIssuedStatus = "ChallengeIssued";
        private const string CredentialErrorPrefix = "Credential_Error_";
        private const string ExpectedResendRequestedKey = "Credential_Message_ResendRequested";
        private const string InitialVerificationCode = "123456";
        private const string RetriedVerificationCode = "654321";
        private const string ResetAuthorizationToken = "fixture-reset-token";
        private const string CultureName = "en-US";
        private const string PlayerEmail = "player@example.com";

        private static readonly string[] RejectedCodeStatuses =
        {
            InvalidCodeStatus,
            CodeExpiredStatus,
            CodeUnavailableStatus,
            AttemptsExceededStatus,
            UnavailableStatus,
            ConnectionFailedStatus,
            ConnectionTimeoutStatus,
            ClientConfigurationInvalidStatus
        };

        [TestCaseSource(nameof(RejectedCodeStatuses))]
        [Apartment(ApartmentState.STA)]
        public void ConfirmCodeCommand_RejectedCode_ShowsFeedback(string status)
        {
            using (EmailChallengeViewModel viewModel = CreateModel(status))
            {
                viewModel.VerificationCode = InitialVerificationCode;

                viewModel.ConfirmCodeCommand.Execute(null);

                Assert.That(viewModel.FeedbackResourceKey, Is.EqualTo(CredentialErrorPrefix + status));
            }
        }

        [TestCase(InvalidCodeStatus, true)]
        [TestCase(CodeExpiredStatus, false)]
        [TestCase(CodeUnavailableStatus, false)]
        [TestCase(AttemptsExceededStatus, false)]
        [TestCase(UnavailableStatus, true)]
        [TestCase(ConnectionFailedStatus, true)]
        [TestCase(ConnectionTimeoutStatus, true)]
        [TestCase(ClientConfigurationInvalidStatus, true)]
        [Apartment(ApartmentState.STA)]
        public void ConfirmCodeCommand_RejectedCode_AppliesRetryPolicy(string status, bool canRetry)
        {
            using (EmailChallengeViewModel viewModel = CreateModel(status))
            {
                viewModel.VerificationCode = InitialVerificationCode;

                viewModel.ConfirmCodeCommand.Execute(null);

                Assert.That(viewModel.ConfirmCodeCommand.CanExecute(null), Is.EqualTo(canRetry));
            }
        }

        [TestCaseSource(nameof(RejectedCodeStatuses))]
        [Apartment(ApartmentState.STA)]
        public void ConfirmCodeCommand_RejectedCode_DoesNotVerifyEmail(string status)
        {
            using (EmailChallengeViewModel viewModel = CreateModel(status))
            {
                viewModel.VerificationCode = InitialVerificationCode;

                viewModel.ConfirmCodeCommand.Execute(null);

                Assert.That(viewModel.HasEmailBeenVerified, Is.False);
            }
        }

        [TestCaseSource(nameof(RejectedCodeStatuses))]
        [Apartment(ApartmentState.STA)]
        public void ResendCodeCommand_RejectedCode_AllowsNewConfirmation(string status)
        {
            using (EmailChallengeViewModel viewModel = CreateModel(status))
            {
                viewModel.VerificationCode = InitialVerificationCode;
                viewModel.ConfirmCodeCommand.Execute(null);
                viewModel.ResendCodeCommand.Execute(null);

                viewModel.VerificationCode = RetriedVerificationCode;

                Assert.That(viewModel.ConfirmCodeCommand.CanExecute(null), Is.True);
            }
        }

        [TestCaseSource(nameof(RejectedCodeStatuses))]
        [Apartment(ApartmentState.STA)]
        public void ResendCodeCommand_RejectedCode_ShowsResendFeedback(string status)
        {
            using (EmailChallengeViewModel viewModel = CreateModel(status))
            {
                viewModel.VerificationCode = InitialVerificationCode;
                viewModel.ConfirmCodeCommand.Execute(null);
                viewModel.ResendCodeCommand.Execute(null);

                viewModel.VerificationCode = RetriedVerificationCode;

                Assert.That(viewModel.FeedbackResourceKey, Is.EqualTo(ExpectedResendRequestedKey));
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        [Apartment(ApartmentState.STA)]
        public void ConfirmCodeCommand_RecoveryCodeConfirmed_ClosesOnlyAfterReset(bool isSignInRequired)
        {
            IAccountCredentialClient client = Substitute.For<IAccountCredentialClient>();
            client.ExecuteAsync(AccountCredentialOperation.ConfirmRecoveryCode,
                Arg.Any<AccountCredentialSubmission>()).Returns(Task.FromResult(new AccountCredentialNotice
                {
                    Status = CodeConfirmedStatus,
                    PasswordResetAuthorizationToken = ResetAuthorizationToken
                }));
            IAccountCredentialDialogService dialogs = Substitute.For<IAccountCredentialDialogService>();
            dialogs.IsSignInRequiredAfterReset(ResetAuthorizationToken).Returns(isSignInRequired);
            bool hasRequestedClose = false;
            using (RecoverPasswordViewModel viewModel = new RecoverPasswordViewModel(
                new AccountCredentialUiContext
                {
                    Client = client,
                    Dialogs = dialogs
                }, new AccountEmailChallengeContext(new AccountCredentialNotice(), PlayerEmail, false)))
            {
                viewModel.CloseRequested += (_, __) => hasRequestedClose = true;
                viewModel.VerificationCode = InitialVerificationCode;

                viewModel.ConfirmCodeCommand.Execute(null);

                Assert.That(hasRequestedClose, Is.EqualTo(isSignInRequired));
            }
        }

        private static EmailChallengeViewModel CreateModel(string confirmationStatus)
        {
            IAccountCredentialClient client = Substitute.For<IAccountCredentialClient>();
            client.ExecuteAsync(AccountCredentialOperation.ConfirmRegistrationEmail,
                Arg.Any<AccountCredentialSubmission>()).Returns(Task.FromResult(new AccountCredentialNotice
            {
                Status = confirmationStatus
            }));
            client.ExecuteAsync(AccountCredentialOperation.ResendRegistrationCode,
                Arg.Any<AccountCredentialSubmission>()).Returns(Task.FromResult(new AccountCredentialNotice
            {
                Status = ChallengeIssuedStatus,
                ChallengeId = Guid.NewGuid()
            }));
            var services = new AccountCredentialUiContext
            {
                Client = client,
                GetCultureName = () => CultureName
            };
            var context = new AccountEmailChallengeContext(new AccountCredentialNotice
            {
                ChallengeId = Guid.NewGuid()
            }, PlayerEmail, true);
            return new EmailChallengeViewModel(services, context);
        }
    }
}
