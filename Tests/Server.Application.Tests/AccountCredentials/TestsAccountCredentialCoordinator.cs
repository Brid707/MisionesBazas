using System;
using System.Linq;
using Application.Models;
using Application.Ports;
using Application.UseCases;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Rules.Rules;

namespace Server.Application.Tests
{
    [TestFixture]
    public sealed class TestsAccountCredentialCoordinator
    {
        private const int TestAccountUserId = 1;
        private const int BannedAccountResolution = 0;
        private const int ZeroRemainingAttempts = 0;
        private const int ActiveRemainingAttempts = 2;
        private const int ExpiredOffsetMinutes = -1;
        private const int ActiveOffsetMinutes = 10;
        private const byte MatchingDigestByte = 1;
        private const byte DifferentDigestByte = 2;
        private const int ExpectedSingleCallCount = 1;
        private const string TestVerificationCode = "123456";
        private const string TestSessionToken = "fixture-session";
        private const string TestPassword = "Fixture#Pass2026";
        private const string TestEmail = "player@example.com";
        private const string EnglishCultureName = "en-US";
        private const string TestRequestOrigin = "origin";
        private ITransactionalEmailSender _sender;

        [SetUp]
        public void SetUp()
        {
            _sender = Substitute.For<ITransactionalEmailSender>();
        }

        [Test]
        public void RequestCode_QueueAdmission_ReturnsExpectedStatus([Values] bool isAccepted,
            [Values] bool hasAccount, [Values] bool isRegistration)
        {
            AccountCredentialUseCase coordinator = CreateCoordinatorForRequest(isAccepted, hasAccount,
                isRegistration);

            AccountCredentialOutcome outcome = RequestCode(coordinator, isRegistration);

            Assert.That(outcome.Status, Is.EqualTo(isAccepted
                ? AccountCredentialStatus.ChallengeIssued
                : AccountCredentialStatus.Unavailable));
        }

        [Test]
        public void RequestCode_QueueAdmission_SuppressesDeliveryOnlyWithoutAccount([Values] bool isAccepted,
            [Values] bool hasAccount, [Values] bool isRegistration)
        {
            AccountCredentialUseCase coordinator = CreateCoordinatorForRequest(isAccepted, hasAccount,
                isRegistration);

            RequestCode(coordinator, isRegistration);

            Assert.That(_sender.ReceivedCalls().Count(call => call.GetMethodInfo().Name
                == nameof(ITransactionalEmailSender.HasEnqueued)
                && ((TransactionalEmailMessage)call.GetArguments()[0]).ShouldSuppressDelivery == !hasAccount),
                Is.EqualTo(ExpectedSingleCallCount));
        }

        [Test]
        public void RequestCode_QueueAdmission_ReturnsChallengeOnlyWhenAccepted([Values] bool isAccepted,
            [Values] bool hasAccount, [Values] bool isRegistration)
        {
            AccountCredentialUseCase coordinator = CreateCoordinatorForRequest(isAccepted, hasAccount,
                isRegistration);

            AccountCredentialOutcome outcome = RequestCode(coordinator, isRegistration);

            Assert.That(outcome.ChallengeId == Guid.Empty, Is.EqualTo(!isAccepted));
        }

        [TestCase(EmailChallengeConfirmationResult.InvalidCode, AccountCredentialStatus.InvalidCode)]
        [TestCase(EmailChallengeConfirmationResult.Expired, AccountCredentialStatus.CodeExpired)]
        [TestCase(EmailChallengeConfirmationResult.UnavailableCode, AccountCredentialStatus.CodeUnavailable)]
        [TestCase(EmailChallengeConfirmationResult.AttemptsExceeded, AccountCredentialStatus.AttemptsExceeded)]
        [TestCase(EmailChallengeConfirmationResult.Unavailable, AccountCredentialStatus.Unavailable)]
        public void ConfirmCode_InternalRejection_MapsToPublicStatus(EmailChallengeConfirmationResult result,
            AccountCredentialStatus expectedStatus)
        {
            AccountCredentialRequest request = CreateConfirmationRequest();
            AccountCredentialUseCase coordinator = CreateCoordinatorForRejection(request.ChallengeId, result);

            AccountCredentialOutcome outcome = coordinator.ConfirmCode(request, true);

            Assert.That(outcome.Status, Is.EqualTo(expectedStatus));
        }

        [TestCase(EmailChallengeConfirmationResult.InvalidCode)]
        [TestCase(EmailChallengeConfirmationResult.Expired)]
        [TestCase(EmailChallengeConfirmationResult.UnavailableCode)]
        [TestCase(EmailChallengeConfirmationResult.AttemptsExceeded)]
        [TestCase(EmailChallengeConfirmationResult.Unavailable)]
        public void ConfirmCode_InternalRejection_DoesNotIssueToken(EmailChallengeConfirmationResult result)
        {
            AccountCredentialRequest request = CreateConfirmationRequest();
            AccountCredentialUseCase coordinator = CreateCoordinatorForRejection(request.ChallengeId, result);

            AccountCredentialOutcome outcome = coordinator.ConfirmCode(request, true);

            Assert.That(outcome.PasswordResetAuthorizationToken, Is.Null);
        }

        private static AccountCredentialRequest CreateConfirmationRequest()
        {
            return new AccountCredentialRequest
            {
                ChallengeId = Guid.NewGuid(),
                VerificationCode = TestVerificationCode
            };
        }

        private static AccountCredentialOutcome RequestCode(AccountCredentialUseCase coordinator, bool isRegistration)
        {
            var request = new AccountCredentialRequest { Email = TestEmail, EmailCultureName = EnglishCultureName };
            return isRegistration
                ? coordinator.RequestRegistrationVerification(request, TestRequestOrigin)
                : coordinator.RequestRecovery(request, TestRequestOrigin);
        }

        [TestCase(TestAccountUserId, AccountCredentialStatus.PasswordUpdated)]
        [TestCase(BannedAccountResolution, AccountCredentialStatus.NotAllowed)]
        public void ChangeOwnPassword_ActiveSession_RequiresUnbannedAccount(int unbannedAccountUserId,
            AccountCredentialStatus expectedStatus)
        {
            IAccountAccessPolicy accountAccess = Substitute.For<IAccountAccessPolicy>();
            accountAccess.ResolveAllowedAccountUserId(TestSessionToken).Returns(TestAccountUserId);
            accountAccess.ResolveUnbannedAccountUserId(TestSessionToken).Returns(unbannedAccountUserId);
            IAccountCredentialRepository repository = Substitute.For<IAccountCredentialRepository>();
            repository.HasReplacedPassword(Arg.Any<AccountPasswordReplacement>()).Returns(true);
            var coordinator = new AccountCredentialUseCase(new AccountCredentialDependencyContext
            {
                AccountAccess = accountAccess,
                Challenges = new FakeAccountCredentialChallengeStore(),
                Repository = repository,
                Cryptography = Substitute.For<IAccountCredentialCryptography>(),
                SystemClock = Substitute.For<ISystemClock>()
            }, _sender);

            AccountCredentialOutcome outcome = coordinator.ChangeOwnPassword(new AccountCredentialRequest
            {
                AccountSessionToken = TestSessionToken,
                CurrentPassword = TestPassword,
                NewPassword = TestPassword
            });

            Assert.That(outcome.Status, Is.EqualTo(expectedStatus));
        }

        private AccountCredentialUseCase CreateCoordinatorForRequest(bool isAccepted, bool hasAccount,
            bool isRegistration)
        {
            IAccountCredentialRepository repository = Substitute.For<IAccountCredentialRepository>();
            repository.FindEligibleAccountUserId(TestEmail, isRegistration)
                .Returns(hasAccount ? TestAccountUserId : (int?)null);
            IAccountCredentialCryptography cryptography = Substitute.For<IAccountCredentialCryptography>();
            cryptography.GenerateVerificationCode().Returns(TestVerificationCode);
            cryptography.ComputeDigest(Arg.Any<string>()).Returns(new[] { MatchingDigestByte });
            var store = new FakeAccountCredentialChallengeStore();
            _sender.IsConfigured.Returns(true);
            _sender.HasEnqueued(Arg.Any<TransactionalEmailMessage>()).Returns(isAccepted);
            ISystemClock systemClock = Substitute.For<ISystemClock>();
            systemClock.UtcNow.Returns(_ => DateTime.UtcNow);
            IIdentifierGenerator identifierGenerator = Substitute.For<IIdentifierGenerator>();
            identifierGenerator.GenerateGuid().Returns(_ => Guid.NewGuid());
            return new AccountCredentialUseCase(new AccountCredentialDependencyContext
            {
                Repository = repository,
                Cryptography = cryptography,
                Challenges = store,
                SystemClock = systemClock,
                IdentifierGenerator = identifierGenerator
            }, _sender);
        }

        private static AccountCredentialUseCase CreateCoordinatorForRejection(Guid challengeId,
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
            repository.HasMarkedEmailVerified(Arg.Any<int>()).Returns(false);
            ISystemClock systemClock = Substitute.For<ISystemClock>();
            systemClock.UtcNow.Returns(_ => DateTime.UtcNow);
            IIdentifierGenerator identifierGenerator = Substitute.For<IIdentifierGenerator>();
            identifierGenerator.GenerateGuid().Returns(_ => Guid.NewGuid());
            return new AccountCredentialUseCase(new AccountCredentialDependencyContext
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
