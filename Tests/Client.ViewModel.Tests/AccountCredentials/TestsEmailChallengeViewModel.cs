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
        public void ConfirmCodeCommand_RejectedCode_ShowsRejectedCodeFeedback(string status, bool canRetry)
        {
            using (EmailChallengeViewModel viewModel = CreateModel(status))
            {
                viewModel.VerificationCode = "123456";

                viewModel.ConfirmCodeCommand.Execute(null);

                Assert.That(viewModel.FeedbackResourceKey, Is.EqualTo("Credential_" + status));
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
        public void ConfirmCodeCommand_RejectedCode_AppliesRetryPolicy(string status, bool canRetry)
        {
            using (EmailChallengeViewModel viewModel = CreateModel(status))
            {
                viewModel.VerificationCode = "123456";

                viewModel.ConfirmCodeCommand.Execute(null);

                Assert.That(viewModel.ConfirmCodeCommand.CanExecute(null), Is.EqualTo(canRetry));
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
        public void ConfirmCodeCommand_RejectedCode_DoesNotVerifyEmail(string status, bool canRetry)
        {
            using (EmailChallengeViewModel viewModel = CreateModel(status))
            {
                viewModel.VerificationCode = "123456";

                viewModel.ConfirmCodeCommand.Execute(null);

                Assert.That(viewModel.HasEmailBeenVerified, Is.False);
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
        public void ResendCodeCommand_RejectedCode_AllowsNewConfirmation(string status, bool canRetry)
        {
            using (EmailChallengeViewModel viewModel = CreateModel(status))
            {
                viewModel.VerificationCode = "123456";
                viewModel.ConfirmCodeCommand.Execute(null);
                viewModel.ResendCodeCommand.Execute(null);

                viewModel.VerificationCode = "654321";

                Assert.That(viewModel.ConfirmCodeCommand.CanExecute(null), Is.True);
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
        public void ResendCodeCommand_RejectedCode_ShowsResendFeedback(string status, bool canRetry)
        {
            using (EmailChallengeViewModel viewModel = CreateModel(status))
            {
                viewModel.VerificationCode = "123456";
                viewModel.ConfirmCodeCommand.Execute(null);
                viewModel.ResendCodeCommand.Execute(null);

                viewModel.VerificationCode = "654321";

                Assert.That(viewModel.FeedbackResourceKey, Is.EqualTo("Credential_ResendRequested"));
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
            var services = new AccountCredentialUiServices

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
