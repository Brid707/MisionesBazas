using System;
using System.Threading.Tasks;

using Application.Models;
using Application.Ports;
using Application.UseCases;
using NSubstitute;
using NUnit.Framework;

namespace Server.Application.Tests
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
            IAccountCredentialChallengeStore challenges = Substitute.For<IAccountCredentialChallengeStore>();
            challenges.ConfirmChallenge(Arg.Any<AccountEmailChallengeConfirmation>(), Arg.Any<Func<int,
                bool>>()).Returns(result);
            IAccountCredentialCryptography cryptography = Substitute.For<IAccountCredentialCryptography>();
            var coordinator = new AccountCredentialCoordinator(new AccountCredentialDependencies
            {
                Challenges = challenges,
                Cryptography = cryptography,
                Repository = Substitute.For<IAccountCredentialRepository>()
            }, Substitute.For<ITransactionalEmailSender>());

            AccountCredentialOutcome outcome = coordinator.ConfirmCode(new AccountCredentialRequest
            {
                ChallengeId = Guid.NewGuid(),
                VerificationCode = "123456"
            }, true);

            Assert.That(outcome.Status, Is.EqualTo(expectedStatus));
        }

        [TestCase(EmailChallengeConfirmationResult.InvalidCode, "InvalidCode")]
        [TestCase(EmailChallengeConfirmationResult.Expired, "CodeExpired")]
        [TestCase(EmailChallengeConfirmationResult.UnavailableCode, "CodeUnavailable")]
        [TestCase(EmailChallengeConfirmationResult.AttemptsExceeded, "AttemptsExceeded")]
        [TestCase(EmailChallengeConfirmationResult.Unavailable, "Unavailable")]
        public void ConfirmCode_InternalRejection_DoesNotIssueResetAuthorization(
            EmailChallengeConfirmationResult result, string expectedStatus)
        {
            IAccountCredentialChallengeStore challenges = Substitute.For<IAccountCredentialChallengeStore>();
            challenges.ConfirmChallenge(Arg.Any<AccountEmailChallengeConfirmation>(), Arg.Any<Func<int,
                bool>>()).Returns(result);
            IAccountCredentialCryptography cryptography = Substitute.For<IAccountCredentialCryptography>();
            var coordinator = new AccountCredentialCoordinator(new AccountCredentialDependencies
            {
                Challenges = challenges,
                Cryptography = cryptography,
                Repository = Substitute.For<IAccountCredentialRepository>()
            }, Substitute.For<ITransactionalEmailSender>());

            AccountCredentialOutcome outcome = coordinator.ConfirmCode(new AccountCredentialRequest
            {
                ChallengeId = Guid.NewGuid(),
                VerificationCode = "123456"
            }, true);

            Assert.That(outcome.PasswordResetAuthorizationToken, Is.Null);
        }
    }
}
