using System;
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
        [TestCase("InvalidCode", true)]
        [TestCase("CodeExpired", false)]
        [TestCase("CodeUnavailable", false)]
        [TestCase("AttemptsExceeded", false)]
        [TestCase("Unavailable", true)]
        [TestCase("ConnectionFailed", true)]
        [TestCase("ConnectionTimeout", true)]
        [TestCase("ClientConfigurationInvalid", true)]
        [Apartment(System.Threading.ApartmentState.STA)]
        public void ConfirmCodeCommand_RejectedCode_AppliesPolicyAndFeedback(string status, bool canRetry)
        {
            using (EmailChallengeViewModel viewModel = CreateModel(status))
            {
                viewModel.VerificationCode = "123456";

                viewModel.ConfirmCodeCommand.Execute(null);

                Assert.Multiple(() =>
                {
                    Assert.That(viewModel.FeedbackResourceKey, Is.EqualTo("Credential_Error_" + status));
                    Assert.That(viewModel.ConfirmCodeCommand.CanExecute(null), Is.EqualTo(canRetry));
                    Assert.That(viewModel.HasEmailBeenVerified, Is.False);
                });
            }
        }

        [TestCase("InvalidCode", true)]
        [TestCase("CodeExpired", false)]
        [TestCase("CodeUnavailable", false)]
        [TestCase("AttemptsExceeded", false)]
        [TestCase("Unavailable", true)]
        [TestCase("ConnectionFailed", true)]
        [TestCase("ConnectionTimeout", true)]
        [TestCase("ClientConfigurationInvalid", true)]
        [Apartment(System.Threading.ApartmentState.STA)]
        public void ResendCodeCommand_RejectedCode_AllowsNewConfirmationAndShowsFeedback(string status, bool canRetry)
        {
            using (EmailChallengeViewModel viewModel = CreateModel(status))
            {
                viewModel.VerificationCode = "123456";
                viewModel.ConfirmCodeCommand.Execute(null);
                viewModel.ResendCodeCommand.Execute(null);

                viewModel.VerificationCode = "654321";

                Assert.Multiple(() =>
                {
                    Assert.That(viewModel.ConfirmCodeCommand.CanExecute(null), Is.True);
                    Assert.That(viewModel.FeedbackResourceKey, Is.EqualTo("Credential_Message_ResendRequested"));
                });
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        [Apartment(System.Threading.ApartmentState.STA)]
        public void ConfirmCodeCommand_RecoveryCodeConfirmed_ClosesOnlyAfterReset(bool isSignInRequired)
        {
            const string AuthorizationToken = "fixture-reset-token";
            IAccountCredentialClient client = Substitute.For<IAccountCredentialClient>();
            client.ExecuteAsync(AccountCredentialOperation.ConfirmRecoveryCode,
                Arg.Any<AccountCredentialSubmission>()).Returns(Task.FromResult(new AccountCredentialNotice
                {
                    Status = "CodeConfirmed",
                    PasswordResetAuthorizationToken = AuthorizationToken
                }));
            IAccountCredentialDialogService dialogs = Substitute.For<IAccountCredentialDialogService>();
            dialogs.IsSignInRequiredAfterReset(AuthorizationToken).Returns(isSignInRequired);
            bool hasRequestedClose = false;
            using (RecoverPasswordViewModel viewModel = new RecoverPasswordViewModel(
                new AccountCredentialUiContext
                {
                    Client = client,
                    Dialogs = dialogs
                }, new AccountEmailChallengeContext(new AccountCredentialNotice(), "player@example.com", false)))
            {
                viewModel.CloseRequested += (_, __) => hasRequestedClose = true;
                viewModel.VerificationCode = "123456";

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
                Status = "ChallengeIssued",
                ChallengeId = Guid.NewGuid()
            }));
            var services = new AccountCredentialUiContext
            {
                Client = client,
                GetCultureName = () => "en-US"
            };
            var context = new AccountEmailChallengeContext(new AccountCredentialNotice
            {
                ChallengeId = Guid.NewGuid()
            }, "player@example.com", true);
            return new EmailChallengeViewModel(services, context);
        }
    }
}
