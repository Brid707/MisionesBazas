using System.Threading.Tasks;
using System;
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
    public sealed class TestsEmailChallengeFeedback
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
        public void ConfirmationFeedback_ResendRestoresConfirmation(string status, bool canRetry)
        {
            var client = Substitute.For<IAccountCredentialClient>();
            client.ExecuteAsync(AccountCredentialOperation.ConfirmRegistrationEmail,
                Arg.Any<AccountCredentialSubmission>()).Returns(Task.FromResult(new AccountCredentialNotice
                {
                    Status = status
                }));
            client.ExecuteAsync(AccountCredentialOperation.ResendRegistrationCode,
                Arg.Any<AccountCredentialSubmission>()).Returns(Task.FromResult(new AccountCredentialNotice
                {
                    Status = "ChallengeIssued", ChallengeId = Guid.NewGuid()
                }));
            var services = new AccountCredentialUiServices { Client = client, GetCultureName = () => "en-US" };
            var context = new AccountEmailChallengeContext(new AccountCredentialNotice
            {
                ChallengeId = Guid.NewGuid()
            }, "player@example.com", true);
            using (var viewModel = new EmailChallengeViewModel(services, context))
            {
                viewModel.VerificationCode = "123456";
                viewModel.ConfirmCodeCommand.Execute(null);
                Assert.That(viewModel.FeedbackResourceKey, Is.EqualTo("Credential_" + status));
                Assert.That(viewModel.ConfirmCodeCommand.CanExecute(null), Is.EqualTo(canRetry));
                Assert.That(viewModel.WasEmailVerified, Is.False);
                viewModel.ResendCodeCommand.Execute(null);
                viewModel.VerificationCode = "654321";
                Assert.That(viewModel.ConfirmCodeCommand.CanExecute(null), Is.True);
                Assert.That(viewModel.FeedbackResourceKey, Is.EqualTo("Credential_ResendRequested"));
            }
        }
    }
}
