using System.IO;
using System.Linq;
using System.Reflection;
using System;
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
        public void RequestCode_QueueAdmission_IsIndependentOfAccount(bool accepted, bool accountExists,
            bool isRegistration)
        {
            var repository = Substitute.For<IAccountCredentialRepository>();
            repository.FindEligibleAccountUserId("player@example.com", isRegistration)
                .Returns(accountExists ? 7 : (int?)null);
            var cryptography = Substitute.For<IAccountCredentialCryptography>();
            cryptography.GenerateVerificationCode().Returns("123456");
            cryptography.ComputeDigest(Arg.Any<string>()).Returns(new byte[] { 1 });
            var store = new MemoryAccountCredentialChallengeStore();
            var sender = Substitute.For<ITransactionalEmailSender>();
            sender.IsConfigured.Returns(true);
            sender.TryEnqueue(Arg.Any<TransactionalEmailMessage>()).Returns(accepted);
            var coordinator = new AccountCredentialCoordinator(new AccountCredentialDependencies
            {
                Repository = repository,
                Cryptography = cryptography,
                Challenges = store
            }, sender);
            var request = new AccountCredentialRequest { Email = "player@example.com", EmailCultureName = "en-US" };
            AccountCredentialOutcome outcome = isRegistration
                ? coordinator.RequestRegistrationVerification(request, "origin")
                : coordinator.RequestRecovery(request, "origin");
            Assert.That(outcome.Status, Is.EqualTo(accepted ? "ChallengeIssued" : "Unavailable"));
            sender.Received(1).TryEnqueue(Arg.Is<TransactionalEmailMessage>(message =>
                message.SuppressDelivery == !accountExists));
            if (!accepted)
            {
                Assert.That(outcome.ChallengeId, Is.EqualTo(Guid.Empty));
            }
        }
    }
}
