using System;
using System.IO;
using System.Linq;
using System.Reflection;

using Application.Models;
using Application.Ports;
using Application.UseCases;
using Infrastructure.Email;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Server.Application.Tests
{
    [TestFixture]
    public sealed class TestsCredentialDeliveryFailures
    {
        [TestCase(true, true, true)]
        [TestCase(true, false, true)]
        [TestCase(false, true, true)]
        [TestCase(false, false, true)]
        [TestCase(true, true, false)]
        [TestCase(true, false, false)]
        [TestCase(false, true, false)]
        [TestCase(false, false, false)]
        public void RequestCode_QueueAdmission_ReturnsExpectedStatusForAnyAccount(bool isAccepted, bool hasAccount,
            bool isRegistration)
        {
            IAccountCredentialRepository repository = Substitute.For<IAccountCredentialRepository>();
            repository.FindEligibleAccountUserId("player@example.com",
                isRegistration).Returns(hasAccount ? 7 : (int?)null);
            IAccountCredentialCryptography cryptography = Substitute.For<IAccountCredentialCryptography>();
            cryptography.GenerateVerificationCode().Returns("123456");
            cryptography.ComputeDigest(Arg.Any<string>()).Returns(new byte[] { 1 });
            var store = new MemoryAccountCredentialChallengeStore();
            ITransactionalEmailSender sender = Substitute.For<ITransactionalEmailSender>();
            sender.IsConfigured.Returns(true);
            sender.TryEnqueue(Arg.Any<TransactionalEmailMessage>()).Returns(isAccepted);
            ISystemClock systemClock = Substitute.For<ISystemClock>();
            systemClock.UtcNow.Returns(_ => DateTime.UtcNow);
            IIdentifierGenerator identifierGenerator = Substitute.For<IIdentifierGenerator>();
            identifierGenerator.NewGuid().Returns(_ => Guid.NewGuid());
            var coordinator = new AccountCredentialCoordinator(new AccountCredentialDependencies
            {
                Repository = repository,
                Cryptography = cryptography,
                Challenges = store,
                SystemClock = systemClock,
                IdentifierGenerator = identifierGenerator
            }, sender);
            var request = new AccountCredentialRequest
            {
                Email = "player@example.com",
                EmailCultureName = "en-US"
            };

            AccountCredentialOutcome outcome = isRegistration ? coordinator
                .RequestRegistrationVerification(request, "origin") : coordinator.RequestRecovery(request, "origin");

            Assert.That(outcome.Status, Is.EqualTo(isAccepted ? "ChallengeIssued" : "Unavailable"));
        }

        [TestCase(true, true, true)]
        [TestCase(true, false, true)]
        [TestCase(false, true, true)]
        [TestCase(false, false, true)]
        [TestCase(true, true, false)]
        [TestCase(true, false, false)]
        [TestCase(false, true, false)]
        [TestCase(false, false, false)]
        public void RequestCode_QueueAdmission_QueuesCorrectDeliveryMode(bool isAccepted, bool hasAccount,
            bool isRegistration)
        {
            IAccountCredentialRepository repository = Substitute.For<IAccountCredentialRepository>();
            repository.FindEligibleAccountUserId("player@example.com",
                isRegistration).Returns(hasAccount ? 7 : (int?)null);
            IAccountCredentialCryptography cryptography = Substitute.For<IAccountCredentialCryptography>();
            cryptography.GenerateVerificationCode().Returns("123456");
            cryptography.ComputeDigest(Arg.Any<string>()).Returns(new byte[] { 1 });
            var store = new MemoryAccountCredentialChallengeStore();
            ITransactionalEmailSender sender = Substitute.For<ITransactionalEmailSender>();
            sender.IsConfigured.Returns(true);
            sender.TryEnqueue(Arg.Any<TransactionalEmailMessage>()).Returns(isAccepted);
            ISystemClock systemClock = Substitute.For<ISystemClock>();
            systemClock.UtcNow.Returns(_ => DateTime.UtcNow);
            IIdentifierGenerator identifierGenerator = Substitute.For<IIdentifierGenerator>();
            identifierGenerator.NewGuid().Returns(_ => Guid.NewGuid());
            var coordinator = new AccountCredentialCoordinator(new AccountCredentialDependencies
            {
                Repository = repository,
                Cryptography = cryptography,
                Challenges = store,
                SystemClock = systemClock,
                IdentifierGenerator = identifierGenerator
            }, sender);
            var request = new AccountCredentialRequest
            {
                Email = "player@example.com",
                EmailCultureName = "en-US"
            };

            AccountCredentialOutcome outcome = isRegistration ? coordinator
                .RequestRegistrationVerification(request, "origin") : coordinator.RequestRecovery(request, "origin");

            Assert.That(sender.ReceivedCalls().Count(call => call.GetMethodInfo().Name
                == nameof(ITransactionalEmailSender.TryEnqueue) && ((TransactionalEmailMessage)call
                .GetArguments()[0]).ShouldSuppressDelivery == !hasAccount), Is.EqualTo(1));
        }

        [TestCase(true, true, true)]
        [TestCase(true, false, true)]
        [TestCase(false, true, true)]
        [TestCase(false, false, true)]
        [TestCase(true, true, false)]
        [TestCase(true, false, false)]
        [TestCase(false, true, false)]
        [TestCase(false, false, false)]
        public void RequestCode_QueueAdmission_ExposesChallengeOnlyWhenAccepted(bool isAccepted, bool hasAccount,
            bool isRegistration)
        {
            IAccountCredentialRepository repository = Substitute.For<IAccountCredentialRepository>();
            repository.FindEligibleAccountUserId("player@example.com",
                isRegistration).Returns(hasAccount ? 7 : (int?)null);
            IAccountCredentialCryptography cryptography = Substitute.For<IAccountCredentialCryptography>();
            cryptography.GenerateVerificationCode().Returns("123456");
            cryptography.ComputeDigest(Arg.Any<string>()).Returns(new byte[] { 1 });
            var store = new MemoryAccountCredentialChallengeStore();
            ITransactionalEmailSender sender = Substitute.For<ITransactionalEmailSender>();
            sender.IsConfigured.Returns(true);
            sender.TryEnqueue(Arg.Any<TransactionalEmailMessage>()).Returns(isAccepted);
            ISystemClock systemClock = Substitute.For<ISystemClock>();
            systemClock.UtcNow.Returns(_ => DateTime.UtcNow);
            IIdentifierGenerator identifierGenerator = Substitute.For<IIdentifierGenerator>();
            identifierGenerator.NewGuid().Returns(_ => Guid.NewGuid());
            var coordinator = new AccountCredentialCoordinator(new AccountCredentialDependencies
            {
                Repository = repository,
                Cryptography = cryptography,
                Challenges = store,
                SystemClock = systemClock,
                IdentifierGenerator = identifierGenerator
            }, sender);
            var request = new AccountCredentialRequest
            {
                Email = "player@example.com",
                EmailCultureName = "en-US"
            };

            AccountCredentialOutcome outcome = isRegistration ? coordinator
                .RequestRegistrationVerification(request, "origin") : coordinator.RequestRecovery(request, "origin");

            Assert.That(outcome.ChallengeId == Guid.Empty, Is.EqualTo(!isAccepted));
        }
    }
}
