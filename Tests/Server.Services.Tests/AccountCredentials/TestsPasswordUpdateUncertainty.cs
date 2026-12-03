using System;
using System.Linq;
using System.Reflection;
using System.ServiceModel;
using System.Threading.Tasks;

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
        public void ResetPassword_StorageReplyLost_ReportsUnconfirmedResult(bool hasWriteCommitted)
        {
            ISystemClock systemClock = Substitute.For<ISystemClock>();
            systemClock.UtcNow.Returns(_ => DateTime.UtcNow);
            var store = new MemoryAccountCredentialChallengeStore();
            var challengePolicy = new AccountCredentialChallengePolicy(store, systemClock);
            Guid challengeId = Guid.NewGuid();
            DateTime now = DateTime.UtcNow;
            var digest = new byte[]
            {
                1
            };
            challengePolicy.IssueChallenge(new AccountEmailChallengeIssue
            {
                ChallengeId = challengeId,
                Purpose = AccountCredentialRules.PasswordRecoveryPurpose,
                RequestedAtUtc = now,
                VerificationCodeDigest = digest,
                RecipientEmailDigest = digest,
                RequesterDigest = digest
            }, 7);
            challengePolicy.ConfirmChallenge(new AccountEmailChallengeConfirmation
            {
                ChallengeId = challengeId,
                Purpose = AccountCredentialRules.PasswordRecoveryPurpose,
                EvaluatedAtUtc = now,
                VerificationCodeDigest = digest,
                ResetAuthorizationDigest = digest
            }, _ => true);
            IAccountCredentialRepository repository = Substitute.For<IAccountCredentialRepository>();
            int committedWrites = 0;
            repository.ReplacePassword(Arg.Any<AccountPasswordReplacement>()).Returns(_
                => SimulateStorageFailure(hasWriteCommitted, ref committedWrites));
            IAccountCredentialCryptography cryptography = Substitute.For<IAccountCredentialCryptography>();
            cryptography.ComputeDigest(Arg.Any<string>()).Returns(digest);
            var coordinator = new AccountCredentialCoordinator(new AccountCredentialDependencies
            {
                Challenges = store,
                Repository = repository,
                Cryptography = cryptography,
                AccountAccess = Substitute.For<IAccountAccessPolicy>(),
                SystemClock = systemClock
            }, Substitute.For<ITransactionalEmailSender>());
            var service = new AccountCredentialService(coordinator, Substitute.For<ILoggerService>());
            var submission = new global::Services.DataContracts.AccountCredentialSubmission
            {
                NewPassword = "ValidPass1!",
                PasswordResetAuthorizationToken = "opaque-permission"
            };
            string firstStatus = service.ResetPassword(submission).Status;

            string repeatedStatus = service.ResetPassword(submission).Status;

            Assert.That(firstStatus, Is.EqualTo("PasswordUpdateUnconfirmed"));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ResetPassword_StorageReplyLost_RejectsReusedAuthorization(bool hasWriteCommitted)
        {
            ISystemClock systemClock = Substitute.For<ISystemClock>();
            systemClock.UtcNow.Returns(_ => DateTime.UtcNow);
            var store = new MemoryAccountCredentialChallengeStore();
            var challengePolicy = new AccountCredentialChallengePolicy(store, systemClock);
            Guid challengeId = Guid.NewGuid();
            DateTime now = DateTime.UtcNow;
            var digest = new byte[]
            {
                1
            };
            challengePolicy.IssueChallenge(new AccountEmailChallengeIssue
            {
                ChallengeId = challengeId,
                Purpose = AccountCredentialRules.PasswordRecoveryPurpose,
                RequestedAtUtc = now,
                VerificationCodeDigest = digest,
                RecipientEmailDigest = digest,
                RequesterDigest = digest
            }, 7);
            challengePolicy.ConfirmChallenge(new AccountEmailChallengeConfirmation
            {
                ChallengeId = challengeId,
                Purpose = AccountCredentialRules.PasswordRecoveryPurpose,
                EvaluatedAtUtc = now,
                VerificationCodeDigest = digest,
                ResetAuthorizationDigest = digest
            }, _ => true);
            IAccountCredentialRepository repository = Substitute.For<IAccountCredentialRepository>();
            int committedWrites = 0;
            repository.ReplacePassword(Arg.Any<AccountPasswordReplacement>()).Returns(_
                => SimulateStorageFailure(hasWriteCommitted, ref committedWrites));
            IAccountCredentialCryptography cryptography = Substitute.For<IAccountCredentialCryptography>();
            cryptography.ComputeDigest(Arg.Any<string>()).Returns(digest);
            var coordinator = new AccountCredentialCoordinator(new AccountCredentialDependencies
            {
                Challenges = store,
                Repository = repository,
                Cryptography = cryptography,
                AccountAccess = Substitute.For<IAccountAccessPolicy>(),
                SystemClock = systemClock
            }, Substitute.For<ITransactionalEmailSender>());
            var service = new AccountCredentialService(coordinator, Substitute.For<ILoggerService>());
            var submission = new global::Services.DataContracts.AccountCredentialSubmission
            {
                NewPassword = "ValidPass1!",
                PasswordResetAuthorizationToken = "opaque-permission"
            };
            string firstStatus = service.ResetPassword(submission).Status;

            string repeatedStatus = service.ResetPassword(submission).Status;

            Assert.That(repeatedStatus, Is.EqualTo("NotAllowed"));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ResetPassword_StorageReplyLost_DoesNotRepeatPersistence(bool hasWriteCommitted)
        {
            ISystemClock systemClock = Substitute.For<ISystemClock>();
            systemClock.UtcNow.Returns(_ => DateTime.UtcNow);
            var store = new MemoryAccountCredentialChallengeStore();
            var challengePolicy = new AccountCredentialChallengePolicy(store, systemClock);
            Guid challengeId = Guid.NewGuid();
            DateTime now = DateTime.UtcNow;
            var digest = new byte[]
            {
                1
            };
            challengePolicy.IssueChallenge(new AccountEmailChallengeIssue
            {
                ChallengeId = challengeId,
                Purpose = AccountCredentialRules.PasswordRecoveryPurpose,
                RequestedAtUtc = now,
                VerificationCodeDigest = digest,
                RecipientEmailDigest = digest,
                RequesterDigest = digest
            }, 7);
            challengePolicy.ConfirmChallenge(new AccountEmailChallengeConfirmation
            {
                ChallengeId = challengeId,
                Purpose = AccountCredentialRules.PasswordRecoveryPurpose,
                EvaluatedAtUtc = now,
                VerificationCodeDigest = digest,
                ResetAuthorizationDigest = digest
            }, _ => true);
            IAccountCredentialRepository repository = Substitute.For<IAccountCredentialRepository>();
            int committedWrites = 0;
            repository.ReplacePassword(Arg.Any<AccountPasswordReplacement>()).Returns(_
                => SimulateStorageFailure(hasWriteCommitted, ref committedWrites));
            IAccountCredentialCryptography cryptography = Substitute.For<IAccountCredentialCryptography>();
            cryptography.ComputeDigest(Arg.Any<string>()).Returns(digest);
            var coordinator = new AccountCredentialCoordinator(new AccountCredentialDependencies
            {
                Challenges = store,
                Repository = repository,
                Cryptography = cryptography,
                AccountAccess = Substitute.For<IAccountAccessPolicy>(),
                SystemClock = systemClock
            }, Substitute.For<ITransactionalEmailSender>());
            var service = new AccountCredentialService(coordinator, Substitute.For<ILoggerService>());
            var submission = new global::Services.DataContracts.AccountCredentialSubmission
            {
                NewPassword = "ValidPass1!",
                PasswordResetAuthorizationToken = "opaque-permission"
            };
            string firstStatus = service.ResetPassword(submission).Status;

            string repeatedStatus = service.ResetPassword(submission).Status;

            Assert.That(repository.ReceivedCalls().Count(call => call.GetMethodInfo().Name
                == nameof(IAccountCredentialRepository.ReplacePassword)), Is.EqualTo(1));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ResetPassword_StorageReplyLost_PreservesPossibleCommitCount(bool hasWriteCommitted)
        {
            ISystemClock systemClock = Substitute.For<ISystemClock>();
            systemClock.UtcNow.Returns(_ => DateTime.UtcNow);
            var store = new MemoryAccountCredentialChallengeStore();
            var challengePolicy = new AccountCredentialChallengePolicy(store, systemClock);
            Guid challengeId = Guid.NewGuid();
            DateTime now = DateTime.UtcNow;
            var digest = new byte[]
            {
                1
            };
            challengePolicy.IssueChallenge(new AccountEmailChallengeIssue
            {
                ChallengeId = challengeId,
                Purpose = AccountCredentialRules.PasswordRecoveryPurpose,
                RequestedAtUtc = now,
                VerificationCodeDigest = digest,
                RecipientEmailDigest = digest,
                RequesterDigest = digest
            }, 7);
            challengePolicy.ConfirmChallenge(new AccountEmailChallengeConfirmation
            {
                ChallengeId = challengeId,
                Purpose = AccountCredentialRules.PasswordRecoveryPurpose,
                EvaluatedAtUtc = now,
                VerificationCodeDigest = digest,
                ResetAuthorizationDigest = digest
            }, _ => true);
            IAccountCredentialRepository repository = Substitute.For<IAccountCredentialRepository>();
            int committedWrites = 0;
            repository.ReplacePassword(Arg.Any<AccountPasswordReplacement>()).Returns(_
                => SimulateStorageFailure(hasWriteCommitted, ref committedWrites));
            IAccountCredentialCryptography cryptography = Substitute.For<IAccountCredentialCryptography>();
            cryptography.ComputeDigest(Arg.Any<string>()).Returns(digest);
            var coordinator = new AccountCredentialCoordinator(new AccountCredentialDependencies
            {
                Challenges = store,
                Repository = repository,
                Cryptography = cryptography,
                AccountAccess = Substitute.For<IAccountAccessPolicy>(),
                SystemClock = systemClock
            }, Substitute.For<ITransactionalEmailSender>());
            var service = new AccountCredentialService(coordinator, Substitute.For<ILoggerService>());
            var submission = new global::Services.DataContracts.AccountCredentialSubmission
            {
                NewPassword = "ValidPass1!",
                PasswordResetAuthorizationToken = "opaque-permission"
            };
            string firstStatus = service.ResetPassword(submission).Status;

            string repeatedStatus = service.ResetPassword(submission).Status;

            Assert.That(committedWrites, Is.EqualTo(hasWriteCommitted ? 1 : 0));
        }

        private static bool SimulateStorageFailure(bool hasCommitted, ref int writes)
        {
            if (hasCommitted)
            {
                writes++;
            }

            throw new AccountCredentialStorageException("Controlled fixture storage failure.");
        }
    }
}
