using System.Reflection;
using System.ServiceModel;
using System.Threading.Tasks;
using System;
using Application.Models;
using Application.Ports;
using Application.UseCases;
using Infrastructure.Email;
using NSubstitute;
using NUnit.Framework;
using Services.Services;
using TrickTakingMissions.Logging.Abstractions.Ports;
using TrickTakingMissions.Rules.Rules;

namespace Server.Services.Tests
{
    [TestFixture]
    public sealed class TestsPasswordUpdateUncertainty
    {
        [TestCase(false)]
        [TestCase(true)]
        public void Recovery_StorageReplyLost_ReportsUncertaintyAndDoesNotReusePermission(bool writeCommitted)
        {
            var store = new MemoryAccountCredentialChallengeStore();
            Guid challengeId = Guid.NewGuid();
            DateTime now = DateTime.UtcNow;
            var digest = new byte[] { 1 };
            store.IssueChallenge(new AccountEmailChallengeIssue
            {
                ChallengeId = challengeId, Purpose = AccountCredentialRules.PasswordRecoveryPurpose,
                RequestedAtUtc = now, VerificationCodeDigest = digest, RecipientEmailDigest = digest,
                RequesterDigest = digest
            }, 7);
            store.ConfirmChallenge(new AccountEmailChallengeConfirmation
            {
                ChallengeId = challengeId, Purpose = AccountCredentialRules.PasswordRecoveryPurpose,
                EvaluatedAtUtc = now, VerificationCodeDigest = digest, ResetAuthorizationDigest = digest
            }, _ => true);
            var repository = Substitute.For<IAccountCredentialRepository>();
            int committedWrites = 0;
            repository.ReplacePassword(Arg.Any<AccountPasswordReplacement>()).Returns(_ =>
                SimulateStorageFailure(writeCommitted, ref committedWrites));
            var cryptography = Substitute.For<IAccountCredentialCryptography>();
            cryptography.ComputeDigest(Arg.Any<string>()).Returns(digest);
            var coordinator = new AccountCredentialCoordinator(new AccountCredentialDependencies
            {
                Challenges = store, Repository = repository, Cryptography = cryptography,
                AccountAccess = Substitute.For<IAccountAccessPolicy>()
            }, Substitute.For<ITransactionalEmailSender>());
            var service = new AccountCredentialService(coordinator, Substitute.For<ILoggerService>());
            var submission = new global::Services.DataContracts.AccountCredentialSubmission
            {
                NewPassword = "ValidPass1!", PasswordResetAuthorizationToken = "opaque-permission"
            };
            Assert.That(service.ResetPassword(submission).Status, Is.EqualTo("PasswordUpdateUnconfirmed"));
            Assert.That(service.ResetPassword(submission).Status, Is.EqualTo("NotAllowed"));
            repository.Received(1).ReplacePassword(Arg.Any<AccountPasswordReplacement>());
            Assert.That(committedWrites, Is.EqualTo(writeCommitted ? 1 : 0));
        }

        private static bool SimulateStorageFailure(bool committed, ref int writes)
        {
            if (committed)
            {
                writes++;
            }
            throw new AccountCredentialStorageException("Controlled fixture storage failure.");
        }
    }
}
