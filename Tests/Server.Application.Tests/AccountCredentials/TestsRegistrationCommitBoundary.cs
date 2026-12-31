using System;
using System.Linq;

using Application.Models;
using Application.Ports;
using Application.UseCases;
using NSubstitute;
using NUnit.Framework;
using TestSupport;

namespace Server.Application.Tests.AccountCredentials
{
    [TestFixture]
    public sealed class TestsRegistrationCommitBoundary
    {
        private IAccountCredentialRepository _repository;
        private IAccountCredentialCryptography _cryptography;
        private ITransactionalEmailSender _sender;
        private FakeAccountCredentialChallengeStore _challenges;

        [SetUp]
        public void SetUp()
        {
            _repository = Substitute.For<IAccountCredentialRepository>();
            _cryptography = Substitute.For<IAccountCredentialCryptography>();
            _sender = Substitute.For<ITransactionalEmailSender>();
            _challenges = new FakeAccountCredentialChallengeStore();
            _repository.RegisterPendingAccount(Arg.Any<PendingAccountRegistration>()).Returns(7);
            _repository.FindEligibleAccountUserId(Arg.Any<string>(), true).Returns(7);
            _cryptography.ComputePasswordHash(Arg.Any<string>()).Returns("existing-format-test-hash");
            _cryptography.ComputeDigest(Arg.Any<string>()).Returns(new byte[] { 1 });
            _sender.IsConfigured.Returns(true);
        }

        [Test]
        public void RegisterPendingAccount_CodeGenerationFails_DoesNotRegisterAgain()
        {
            _cryptography.GenerateVerificationCode()
                .Returns(callInfo => throw new AccountCredentialCryptographyException());
            AccountCredentialUseCase coordinator = CreateCoordinator();

            ExceptionCapture.Capture<AccountCredentialCryptographyException>(
                () => coordinator.RegisterPendingAccount(CreateRequest(), "local-test"));

            Assert.That(_repository.ReceivedCalls().Count(call => call.GetMethodInfo().Name ==
                nameof(IAccountCredentialRepository.RegisterPendingAccount)), Is.EqualTo(1));
        }

        [Test]
        public void RegisterPendingAccount_EmailQueueRejects_InvalidatesChallenge()
        {
            _cryptography.GenerateVerificationCode().Returns("123456");
            _sender.HasEnqueued(Arg.Any<TransactionalEmailMessage>()).Returns(false);
            AccountCredentialUseCase coordinator = CreateCoordinator();

            coordinator.RegisterPendingAccount(CreateRequest(), "local-test");

            Assert.That(_challenges.GetChallengesSnapshot().Single().IsConsumed, Is.True);
        }

        [Test]
        public void RegisterPendingAccount_EmailQueueRejects_ReturnsUnavailable()
        {
            _cryptography.GenerateVerificationCode().Returns("123456");
            _sender.HasEnqueued(Arg.Any<TransactionalEmailMessage>()).Returns(false);
            AccountCredentialUseCase coordinator = CreateCoordinator();

            AccountCredentialOutcome outcome = coordinator.RegisterPendingAccount(CreateRequest(), "local-test");

            Assert.That(outcome.Status, Is.EqualTo(AccountCredentialStatus.Unavailable));
        }

        private AccountCredentialUseCase CreateCoordinator()
        {
            ISystemClock clock = Substitute.For<ISystemClock>();
            clock.UtcNow.Returns(DateTime.UtcNow);
            IIdentifierGenerator identifiers = Substitute.For<IIdentifierGenerator>();
            identifiers.GenerateGuid().Returns(callInfo => Guid.NewGuid());
            return new AccountCredentialUseCase(new AccountCredentialDependencyContext
            {
                Repository = _repository,
                Cryptography = _cryptography,
                Challenges = _challenges,
                SystemClock = clock,
                IdentifierGenerator = identifiers,
                BlockedEmails = Substitute.For<IBlockedAccountEmailRepository>()
            }, _sender);
        }

        private static AccountCredentialRequest CreateRequest()
        {
            return new AccountCredentialRequest
            {
                Email = "pilot@example.com",
                Username = "pilot_one",
                NewPassword = "ExamplePassword1!",
                EmailCultureName = "es-MX"
            };
        }
    }
}
