using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Threading;
using System;
using Application.Models;
using Infrastructure.Email;
using NUnit.Framework;
using TrickTakingMissions.Rules.Rules;

namespace Server.Application.Tests.AccountCredentials
{
    /// <summary>Verifies process-local lifetime, bounds and single-use credential transitions.</summary>
    [TestFixture]
    public sealed class TestsMemoryAccountCredentialChallengeStore
    {
        private static byte[] Digest(string value)
        {
            byte[] digest;
            using (SHA256 hash = SHA256.Create())
            {
                digest = hash.ComputeHash(Encoding.UTF8.GetBytes(value));
            }

            return digest;
        }

        private static AccountEmailChallengeIssue CreateIssue(DateTime now, string recipient = "recipient",
            byte purpose = AccountCredentialRules.RegistrationVerificationPurpose)
        {
            return new AccountEmailChallengeIssue
            {
                ChallengeId = Guid.NewGuid(),
                RecipientEmailDigest = Digest(recipient),
                RequesterDigest = Digest("origin"),
                VerificationCodeDigest = Digest("verification-code"),
                Purpose = purpose,
                RequestedAtUtc = now
            };
        }

        private static AccountEmailChallengeConfirmation Confirmation(AccountEmailChallengeIssue issue, DateTime now)
        {
            return new AccountEmailChallengeConfirmation
            {
                ChallengeId = issue.ChallengeId,
                Purpose = issue.Purpose,
                VerificationCodeDigest = Digest("verification-code"),
                ResetAuthorizationDigest = Digest("reset-permission"),
                EvaluatedAtUtc = now
            };
        }

        [Test]
        public void CancelChallenge_QueueRejected_CodeCannotVerifyAndCooldownRemains()
        {
            var store = new MemoryAccountCredentialChallengeStore();
            DateTime now = DateTime.UtcNow;
            AccountEmailChallengeIssue issue = CreateIssue(now);
            store.IssueChallenge(issue, 7);
            store.CancelChallenge(issue.ChallengeId);
            bool persisted = false;
            Assert.That(store.ConfirmChallenge(Confirmation(issue, now), _ => persisted = true), Is.False);
            Assert.That(persisted, Is.False);
            Assert.That(store.IssueChallenge(CreateIssue(now.AddSeconds(1)), 7), Is.Null);
        }

        [Test]
        public void ConfirmChallenge_AfterServerRestart_RejectsOldCode()
        {
            DateTime now = DateTime.UtcNow;
            AccountEmailChallengeIssue issue = CreateIssue(now);
            var originalStore = new MemoryAccountCredentialChallengeStore();
            originalStore.IssueChallenge(issue, 1);
            var restartedStore = new MemoryAccountCredentialChallengeStore();
            bool confirmed = restartedStore.ConfirmChallenge(Confirmation(issue, now), _ => true);
            Assert.That(confirmed, Is.False);
        }

        [Test]
        public void IssueChallenge_AfterServerRestart_AllowsNewCodeForSameAccount()
        {
            DateTime now = DateTime.UtcNow;
            var originalStore = new MemoryAccountCredentialChallengeStore();
            originalStore.IssueChallenge(CreateIssue(now), 1);
            var restartedStore = new MemoryAccountCredentialChallengeStore();
            AccountEmailChallengeState replacement = restartedStore.IssueChallenge(CreateIssue(now), 1);
            Assert.That(replacement, Is.Not.Null);
        }

        [Test]
        public void ConfirmChallenge_DigestMutatedOutsideStore_StillAcceptsOriginalCode()
        {
            DateTime now = DateTime.UtcNow;
            AccountEmailChallengeIssue issue = CreateIssue(now);
            var store = new MemoryAccountCredentialChallengeStore();
            AccountEmailChallengeState snapshot = store.IssueChallenge(issue, 1);
            issue.VerificationCodeDigest[0] ^= 1;
            snapshot.VerificationCodeDigest[0] ^= 1;
            bool confirmed = store.ConfirmChallenge(Confirmation(issue, now), _ => true);
            Assert.That(confirmed, Is.True);
        }

        [Test]
        public void ConfirmChallenge_ConsumedCode_RejectsSecondConfirmation()
        {
            DateTime now = DateTime.UtcNow;
            AccountEmailChallengeIssue issue = CreateIssue(now);
            var store = new MemoryAccountCredentialChallengeStore();
            store.IssueChallenge(issue, 1);
            store.ConfirmChallenge(Confirmation(issue, now), _ => true);
            bool confirmedAgain = store.ConfirmChallenge(Confirmation(issue, now), _ => true);
            Assert.That(confirmedAgain, Is.False);
        }

        [Test]
        public void ConfirmChallenge_ExpiredCode_RejectsConfirmation()
        {
            DateTime now = DateTime.UtcNow;
            AccountEmailChallengeIssue issue = CreateIssue(now.AddMinutes(-11));
            var store = new MemoryAccountCredentialChallengeStore();
            store.IssueChallenge(issue, 1);
            bool confirmed = store.ConfirmChallenge(Confirmation(issue, now), _ => true);
            Assert.That(confirmed, Is.False);
        }

        [Test]
        public void ConfirmChallenge_DifferentPurpose_RejectsConfirmation()
        {
            DateTime now = DateTime.UtcNow;
            AccountEmailChallengeIssue issue = CreateIssue(now);
            var store = new MemoryAccountCredentialChallengeStore();
            store.IssueChallenge(issue, 1);
            AccountEmailChallengeConfirmation confirmation = Confirmation(issue, now);
            confirmation.Purpose = AccountCredentialRules.PasswordRecoveryPurpose;
            bool confirmed = store.ConfirmChallenge(confirmation, _ => true);
            Assert.That(confirmed, Is.False);
        }

        [Test]
        public void ConfirmChallenge_AttemptBudgetExhausted_RejectsCorrectCode()
        {
            DateTime now = DateTime.UtcNow;
            AccountEmailChallengeIssue issue = CreateIssue(now);
            var store = new MemoryAccountCredentialChallengeStore();
            store.IssueChallenge(issue, 1);
            AccountEmailChallengeConfirmation wrongCode = Confirmation(issue, now);
            wrongCode.VerificationCodeDigest = Digest("incorrect-code");
            for (int attempt = 0; attempt < AccountCredentialRules.MaximumVerificationAttempts; attempt++)
            {
                store.ConfirmChallenge(wrongCode, _ => true);
            }

            bool confirmed = store.ConfirmChallenge(Confirmation(issue, now), _ => true);
            Assert.That(confirmed, Is.False);
        }

        [Test]
        public void ConfirmChallenge_PersistenceFailure_LeavesCodeAvailableForRetry()
        {
            DateTime now = DateTime.UtcNow;
            AccountEmailChallengeIssue issue = CreateIssue(now);
            var store = new MemoryAccountCredentialChallengeStore();
            store.IssueChallenge(issue, 1);
            bool failureObserved = false;
            try
            {
                store.ConfirmChallenge(Confirmation(issue, now), _ => throw new AccountCredentialStorageException());
            }
            catch (AccountCredentialStorageException)
            {
                failureObserved = true;
            }

            bool confirmed = store.ConfirmChallenge(Confirmation(issue, now), _ => true);
            Assert.That(failureObserved && confirmed, Is.True);
        }

        [Test]
        public void ConfirmChallenge_ConcurrentRequests_PersistsVerificationOnce()
        {
            DateTime now = DateTime.UtcNow;
            AccountEmailChallengeIssue issue = CreateIssue(now);
            var store = new MemoryAccountCredentialChallengeStore();
            store.IssueChallenge(issue, 1);
            int writes = 0;
            Func<int, bool> persist = _ => Interlocked.Increment(ref writes) > 0;
            Parallel.Invoke(() => store.ConfirmChallenge(Confirmation(issue, now), persist), () =>
                store.ConfirmChallenge(Confirmation(issue, now), persist));
            Assert.That(writes, Is.EqualTo(1));
        }

        [Test]
        public void ConfirmChallenge_RecoveryCode_DoesNotWriteVerificationFlag()
        {
            DateTime now = DateTime.UtcNow;
            AccountEmailChallengeIssue issue = CreateIssue(now, "recipient",
                AccountCredentialRules.PasswordRecoveryPurpose);
            var store = new MemoryAccountCredentialChallengeStore();
            store.IssueChallenge(issue, 1);
            int writes = 0;
            store.ConfirmChallenge(Confirmation(issue, now), _ => Interlocked.Increment(ref writes) > 0);
            Assert.That(writes, Is.Zero);
        }

        [Test]
        public void ReplacePassword_ConcurrentResetRequests_PersistsPasswordOnce()
        {
            DateTime now = DateTime.UtcNow;
            AccountEmailChallengeIssue issue = CreateIssue(now, "recipient",
                AccountCredentialRules.PasswordRecoveryPurpose);
            var store = new MemoryAccountCredentialChallengeStore();
            store.IssueChallenge(issue, 1);
            store.ConfirmChallenge(Confirmation(issue, now), _ => true);
            int writes = 0;
            Func<AccountPasswordReplacement, bool> persist = _ => Interlocked.Increment(ref writes) > 0;
            Parallel.Invoke(() => store.ReplacePassword(
                new AccountPasswordReplacement { PasswordResetAuthorizationDigest = Digest("reset-permission") },
                persist), () => store.ReplacePassword(
                new AccountPasswordReplacement { PasswordResetAuthorizationDigest = Digest("reset-permission") },
                persist));
            Assert.That(writes, Is.EqualTo(1));
        }

        [Test]
        public void ReplacePassword_PersistenceReplyLost_DoesNotReuseResetPermission()
        {
            DateTime now = DateTime.UtcNow;
            AccountEmailChallengeIssue issue = CreateIssue(now, "recipient",
                AccountCredentialRules.PasswordRecoveryPurpose);
            var store = new MemoryAccountCredentialChallengeStore();
            store.IssueChallenge(issue, 1);
            store.ConfirmChallenge(Confirmation(issue, now), _ => true);
            try
            {
                store.ReplacePassword(new AccountPasswordReplacement { PasswordResetAuthorizationDigest = Digest(
                    "reset-permission") }, _ => throw new AccountCredentialStorageException());
            }
            catch (AccountCredentialStorageException)
            {
            }

            bool reused = store.ReplacePassword(
                new AccountPasswordReplacement { PasswordResetAuthorizationDigest = Digest("reset-permission") },
                _ => true);
            Assert.That(reused, Is.False);
        }

        [Test]
        public void ReplacePassword_AfterServerRestart_RejectsOldResetPermission()
        {
            DateTime now = DateTime.UtcNow;
            AccountEmailChallengeIssue issue = CreateIssue(now, "recipient",
                AccountCredentialRules.PasswordRecoveryPurpose);
            var originalStore = new MemoryAccountCredentialChallengeStore();
            originalStore.IssueChallenge(issue, 1);
            originalStore.ConfirmChallenge(Confirmation(issue, now), _ => true);
            var restartedStore = new MemoryAccountCredentialChallengeStore();
            bool replaced = restartedStore.ReplacePassword(
                new AccountPasswordReplacement { PasswordResetAuthorizationDigest = Digest("reset-permission") },
                _ => true);
            Assert.That(replaced, Is.False);
        }

        [Test]
        public void IssueChallenge_DuringResendCooldown_RejectsAdditionalCode()
        {
            DateTime now = DateTime.UtcNow;
            var store = new MemoryAccountCredentialChallengeStore();
            store.IssueChallenge(CreateIssue(now), 1);
            AccountEmailChallengeState additional = store.IssueChallenge(CreateIssue(now), 1);
            Assert.That(additional, Is.Null);
        }

        [Test]
        public void IssueChallenge_EmailHourlyBudgetExceeded_RejectsAdditionalCode()
        {
            DateTime now = DateTime.UtcNow;
            var store = new MemoryAccountCredentialChallengeStore();
            for (int request = 0; request < AccountCredentialRules.MaximumRequestsPerEmailHour; request++)
            {
                store.IssueChallenge(CreateIssue(now.AddMinutes(request)), 1);
            }

            AccountEmailChallengeState additional = store.IssueChallenge(CreateIssue(now.AddMinutes(6)), 1);
            Assert.That(additional, Is.Null);
        }

        [Test]
        public void IssueChallenge_OriginBudgetExceeded_RejectsAdditionalRecipient()
        {
            DateTime now = DateTime.UtcNow;
            var store = new MemoryAccountCredentialChallengeStore();
            for (int request = 0; request < AccountCredentialRules.MaximumRequestsPerOriginTenMinutes; request++)
            {
                store.IssueChallenge(CreateIssue(now, "recipient-" + request), request + 1);
            }

            AccountEmailChallengeState additional = store.IssueChallenge(CreateIssue(now, "additional"), 100);
            Assert.That(additional, Is.Null);
        }

        [Test]
        public void IssueChallenge_RateWindowExpired_AllowsFreshRequest()
        {
            DateTime now = DateTime.UtcNow;
            var store = new MemoryAccountCredentialChallengeStore();
            for (int request = 0; request < AccountCredentialRules.MaximumRequestsPerEmailHour; request++)
            {
                store.IssueChallenge(CreateIssue(now.AddMinutes(request)), 1);
            }

            AccountEmailChallengeState additional = store.IssueChallenge(CreateIssue(now.AddHours(2)), 1);
            Assert.That(additional, Is.Not.Null);
        }
    }
}
