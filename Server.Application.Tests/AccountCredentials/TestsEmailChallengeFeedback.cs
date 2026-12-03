using System;

using Application.Models;
using Application.Ports;
using Application.UseCases;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Rules.Rules;

namespace Server.Application.Tests
{
    [TestFixture]
    public sealed class TestsEmailChallengeFeedback
    {
        private const int TestAccountUserId = 1;
        private const int ZeroRemainingAttempts = 0;
        private const int ActiveRemainingAttempts = 2;
        private const int ExpiredOffsetMinutes = -1;
        private const int ActiveOffsetMinutes = 10;
        private const byte MatchingDigestByte = 1;
        private const byte DifferentDigestByte = 2;
        private const string TestVerificationCode = "123456";

        [TestCase(EmailChallengeConfirmationResult.InvalidCode, "InvalidCode")]
        [TestCase(EmailChallengeConfirmationResult.Expired, "CodeExpired")]
        [TestCase(EmailChallengeConfirmationResult.UnavailableCode, "CodeUnavailable")]
        [TestCase(EmailChallengeConfirmationResult.AttemptsExceeded, "AttemptsExceeded")]
        [TestCase(EmailChallengeConfirmationResult.Unavailable, "Unavailable")]
        public void ConfirmCode_InternalRejection_MapsToPublicStatus(EmailChallengeConfirmationResult result,
            string expectedStatus)
        {
            Guid challengeId = Guid.NewGuid();
            AccountCredentialCoordinator coordinator = CreateCoordinatorForRejection(challengeId, result);

            AccountCredentialOutcome outcome = coordinator.ConfirmCode(new AccountCredentialRequest
            {
                ChallengeId = challengeId,
                VerificationCode = TestVerificationCode
            }, true);

            Assert.That(outcome.Status, Is.EqualTo(expectedStatus));
        }

        [TestCase(EmailChallengeConfirmationResult.InvalidCode)]
        [TestCase(EmailChallengeConfirmationResult.Expired)]
        [TestCase(EmailChallengeConfirmationResult.UnavailableCode)]
        [TestCase(EmailChallengeConfirmationResult.AttemptsExceeded)]
        [TestCase(EmailChallengeConfirmationResult.Unavailable)]
        public void ConfirmCode_InternalRejection_DoesNotIssueResetAuthorization(
            EmailChallengeConfirmationResult result)
        {
            Guid challengeId = Guid.NewGuid();
            AccountCredentialCoordinator coordinator = CreateCoordinatorForRejection(challengeId, result);

            AccountCredentialOutcome outcome = coordinator.ConfirmCode(new AccountCredentialRequest
            {
                ChallengeId = challengeId,
                VerificationCode = TestVerificationCode
            }, true);

            Assert.That(outcome.PasswordResetAuthorizationToken, Is.Null);
        }

        private static AccountCredentialCoordinator CreateCoordinatorForRejection(Guid challengeId,
            EmailChallengeConfirmationResult result)
        {
            IAccountCredentialChallengeStore challenges = Substitute.For<IAccountCredentialChallengeStore>();
            challenges.ExecuteUnderAccountLock(Arg.Any<int>(), Arg.Any<Func<EmailChallengeConfirmationResult>>())
                .Returns(callInfo => callInfo.ArgAt<Func<EmailChallengeConfirmationResult>>(1)());
            challenges.ExecuteUnderStateLock(Arg.Any<Func<AccountEmailChallengeState>>())
                .Returns(callInfo => callInfo.ArgAt<Func<AccountEmailChallengeState>>(0)());
            challenges.ExecuteUnderStateLock(Arg.Any<Func<EmailChallengeConfirmationResult>>())
                .Returns(callInfo => callInfo.ArgAt<Func<EmailChallengeConfirmationResult>>(0)());
            challenges.FindChallenge(challengeId).Returns(CreateChallengeState(challengeId, result));

            IAccountCredentialCryptography cryptography = Substitute.For<IAccountCredentialCryptography>();
            cryptography.ComputeDigest(Arg.Any<string>()).Returns(new[] { MatchingDigestByte });

            IAccountCredentialRepository repository = Substitute.For<IAccountCredentialRepository>();
            repository.MarkEmailVerified(Arg.Any<int>()).Returns(false);

            ISystemClock systemClock = Substitute.For<ISystemClock>();
            systemClock.UtcNow.Returns(_ => DateTime.UtcNow);
            IIdentifierGenerator identifierGenerator = Substitute.For<IIdentifierGenerator>();
            identifierGenerator.NewGuid().Returns(_ => Guid.NewGuid());

            return new AccountCredentialCoordinator(new AccountCredentialDependencies
            {
                Challenges = challenges,
                Cryptography = cryptography,
                Repository = repository,
                SystemClock = systemClock,
                IdentifierGenerator = identifierGenerator
            }, Substitute.For<ITransactionalEmailSender>());
        }

        private static AccountEmailChallengeState CreateChallengeState(Guid challengeId,
            EmailChallengeConfirmationResult result)
        {
            AccountEmailChallengeState state = null;
            if (result != EmailChallengeConfirmationResult.UnavailableCode)
            {
                DateTime now = DateTime.UtcNow;
                state = new AccountEmailChallengeState
                {
                    ChallengeId = challengeId,
                    AccountUserId = TestAccountUserId,
                    Purpose = AccountCredentialRules.RegistrationVerificationPurpose,
                    VerificationCodeDigest = result == EmailChallengeConfirmationResult.InvalidCode
                        ? new[] { DifferentDigestByte }
                        : new[] { MatchingDigestByte },
                    ExpiresAtUtc = result == EmailChallengeConfirmationResult.Expired
                        ? now.AddMinutes(ExpiredOffsetMinutes)
                        : now.AddMinutes(ActiveOffsetMinutes),
                    RemainingVerificationAttempts = result == EmailChallengeConfirmationResult.AttemptsExceeded
                        ? ZeroRemainingAttempts
                        : ActiveRemainingAttempts
                };
            }

            return state;
        }
    }
}
