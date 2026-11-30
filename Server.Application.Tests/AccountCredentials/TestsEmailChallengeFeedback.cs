using System;
using System.Threading.Tasks;
using Application.Models;
using Application.Ports;
using Application.UseCases;
using Model.AccountCredentialService;
using Model.Services;
using NSubstitute;
using NUnit.Framework;
using ViewModel.Models;
using ViewModel.Services;
using ViewModel.ViewModels;

namespace Server.Application.Tests.AccountCredentials
{
    [TestFixture]
    public sealed class TestsEmailChallengeFeedback
    {
        [TestCase(EmailChallengeConfirmationResult.InvalidCode, "InvalidCode")]
        [TestCase(EmailChallengeConfirmationResult.Expired, "CodeExpired")]
        [TestCase(EmailChallengeConfirmationResult.UnavailableCode, "CodeUnavailable")]
        [TestCase(EmailChallengeConfirmationResult.AttemptsExceeded, "AttemptsExceeded")]
        [TestCase(EmailChallengeConfirmationResult.Unavailable, "Unavailable")]
        public void ConfirmCode_InternalRejection_MapsToPublicStatus(EmailChallengeConfirmationResult result,
            string expectedStatus)
        {
            var challenges = Substitute.For<IAccountCredentialChallengeStore>();
            challenges.ConfirmChallenge(Arg.Any<AccountEmailChallengeConfirmation>(), Arg.Any<Func<int, bool>>())
                .Returns(result);
            var cryptography = Substitute.For<IAccountCredentialCryptography>();
            var coordinator = new AccountCredentialCoordinator(new AccountCredentialDependencies
            {
                Challenges = challenges,
                Cryptography = cryptography,
                Repository = Substitute.For<IAccountCredentialRepository>()
            }, Substitute.For<ITransactionalEmailSender>());
            AccountCredentialOutcome outcome = coordinator.ConfirmCode(new AccountCredentialRequest
            {
                ChallengeId = Guid.NewGuid(), VerificationCode = "123456"
            }, true);
            Assert.That(outcome.Status, Is.EqualTo(expectedStatus));
            Assert.That(outcome.PasswordResetAuthorizationToken, Is.Null);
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
