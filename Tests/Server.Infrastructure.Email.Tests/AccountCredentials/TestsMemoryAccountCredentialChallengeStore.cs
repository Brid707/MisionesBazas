using System;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

using Application.Models;
using Infrastructure.Email;
using NUnit.Framework;
using TestSupport;
using TrickTakingMissions.Rules.Rules;

namespace Server.Infrastructure.Email.Tests
{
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

        [TestCase(true, 1)]
        [TestCase(true, 2)]
        [TestCase(true, 3)]
        [TestCase(true, 4)]
        [TestCase(true, 5)]
        [TestCase(false, 1)]
        [TestCase(false, 2)]
        [TestCase(false, 3)]
        [TestCase(false, 4)]
        [TestCase(false, 5)]
        public void ConfirmChallenge_WrongCode_UsesExpectedAttemptResult(bool hasAccount, int evaluatedAttempt)
        {
            DateTime now = DateTime.UtcNow;
            AccountEmailChallengeIssue issue = CreateIssue(now);
            var store = new MemoryAccountCredentialChallengeStore();
            store.IssueChallenge(issue, hasAccount ? 1 : (int?)null);
            AccountEmailChallengeConfirmation confirmation = Confirmation(issue, now);
            confirmation.VerificationCodeDigest = Digest("wrong");
            for (int attempt = 1; attempt < evaluatedAttempt; attempt++)
            {
                store.ConfirmChallenge(confirmation, _ => true);
            }
            EmailChallengeConfirmationResult expected = evaluatedAttempt == AccountCredentialRules
                .MaximumVerificationAttempts ? EmailChallengeConfirmationResult
                .AttemptsExceeded : EmailChallengeConfirmationResult.InvalidCode;

            EmailChallengeConfirmationResult result = store.ConfirmChallenge(confirmation, _ => true);

            Assert.That(result, Is.EqualTo(expected));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ConfirmChallenge_ExpiredCode_ReturnsExpiredForAnyAccount(bool hasAccount)
        {
            DateTime now = DateTime.UtcNow;
            AccountEmailChallengeIssue issue = CreateIssue(now);
            var store = new MemoryAccountCredentialChallengeStore();
            int? accountUserId = hasAccount ? 1 : (int?)null;
            store.IssueChallenge(issue, accountUserId);

            EmailChallengeConfirmationResult result = store.ConfirmChallenge(Confirmation(issue,
                now.AddMinutes(11)), _ => true);

            Assert.That(result, Is.EqualTo(EmailChallengeConfirmationResult.Expired));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ConfirmChallenge_ReplacedCode_ReturnsUnavailableForAnyAccount(bool hasAccount)
        {
            DateTime now = DateTime.UtcNow;
            AccountEmailChallengeIssue issue = CreateIssue(now);
            var store = new MemoryAccountCredentialChallengeStore();
            int? accountUserId = hasAccount ? 1 : (int?)null;
            store.IssueChallenge(issue, accountUserId);
            AccountEmailChallengeIssue replacement = CreateIssue(now.AddSeconds(61));
            store.IssueChallenge(replacement, accountUserId);

            EmailChallengeConfirmationResult result = store.ConfirmChallenge(Confirmation(issue,
                now.AddSeconds(62)), _ => true);

            Assert.That(result, Is.EqualTo(EmailChallengeConfirmationResult.UnavailableCode));
        }

        [Test]
        public void ConfirmChallenge_PersistenceDeclined_ReturnsUnavailable()
        {
            DateTime now = DateTime.UtcNow;
            AccountEmailChallengeIssue issue = CreateIssue(now);
            var store = new MemoryAccountCredentialChallengeStore();
            store.IssueChallenge(issue, 1);

            EmailChallengeConfirmationResult result = store.ConfirmChallenge(Confirmation(issue, now), _ => false);

            Assert.That(result, Is.EqualTo(EmailChallengeConfirmationResult.Unavailable));
        }

        [Test]
        public void ConfirmChallenge_PreviousPersistenceDeclined_AllowsRetry()
        {
            DateTime now = DateTime.UtcNow;
            AccountEmailChallengeIssue issue = CreateIssue(now);
            var store = new MemoryAccountCredentialChallengeStore();
            store.IssueChallenge(issue, 1);
            store.ConfirmChallenge(Confirmation(issue, now), _ => false);

            EmailChallengeConfirmationResult result = store.ConfirmChallenge(Confirmation(issue, now), _ => true);

            Assert.That(result, Is.EqualTo(EmailChallengeConfirmationResult.Confirmed));
        }

        [Test]
        public void ConfirmChallenge_CancelledChallenge_RejectsCode()
        {
            var store = new MemoryAccountCredentialChallengeStore();
            DateTime now = DateTime.UtcNow;
            AccountEmailChallengeIssue issue = CreateIssue(now);
            store.IssueChallenge(issue, 7);
            store.CancelChallenge(issue.ChallengeId);

            EmailChallengeConfirmationResult result = store.ConfirmChallenge(Confirmation(issue, now), _ => true);

            Assert.That(result, Is.EqualTo(EmailChallengeConfirmationResult.UnavailableCode));
        }

        [Test]
        public void ConfirmChallenge_CancelledChallenge_DoesNotPersistVerification()
        {
            var store = new MemoryAccountCredentialChallengeStore();
            DateTime now = DateTime.UtcNow;
            AccountEmailChallengeIssue issue = CreateIssue(now);
            store.IssueChallenge(issue, 7);
            store.CancelChallenge(issue.ChallengeId);
            bool hasPersisted = false;

            store.ConfirmChallenge(Confirmation(issue, now), _ => hasPersisted = true);

            Assert.That(hasPersisted, Is.False);
        }

        [Test]
        public void IssueChallenge_CancelledPreviousChallenge_PreservesCooldown()
        {
            var store = new MemoryAccountCredentialChallengeStore();
            DateTime now = DateTime.UtcNow;
            AccountEmailChallengeIssue issue = CreateIssue(now);
            store.IssueChallenge(issue, 7);
            store.CancelChallenge(issue.ChallengeId);

            AccountEmailChallengeState result = store.IssueChallenge(CreateIssue(now.AddSeconds(1)), 7);

            Assert.That(result, Is.Null);
        }

        [Test]
        public void ConfirmChallenge_AfterServerRestart_RejectsOldCode()
        {
            DateTime now = DateTime.UtcNow;
            AccountEmailChallengeIssue issue = CreateIssue(now);
            var originalStore = new MemoryAccountCredentialChallengeStore();
            originalStore.IssueChallenge(issue, 1);
            var restartedStore = new MemoryAccountCredentialChallengeStore();

            EmailChallengeConfirmationResult confirmed = restartedStore.ConfirmChallenge(Confirmation(issue, now),
                _ => true);

            Assert.That(confirmed, Is.EqualTo(EmailChallengeConfirmationResult.UnavailableCode));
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

            EmailChallengeConfirmationResult confirmed = store.ConfirmChallenge(Confirmation(issue, now), _ => true);

            Assert.That(confirmed, Is.EqualTo(EmailChallengeConfirmationResult.Confirmed));
        }

        [Test]
        public void ConfirmChallenge_ConsumedCode_RejectsSecondConfirmation()
        {
            DateTime now = DateTime.UtcNow;
            AccountEmailChallengeIssue issue = CreateIssue(now);
            var store = new MemoryAccountCredentialChallengeStore();
            store.IssueChallenge(issue, 1);
            store.ConfirmChallenge(Confirmation(issue, now), _ => true);

            EmailChallengeConfirmationResult confirmedAgain = store.ConfirmChallenge(Confirmation(issue, now),
                _ => true);

            Assert.That(confirmedAgain, Is.EqualTo(EmailChallengeConfirmationResult.UnavailableCode));
        }

        [Test]
        public void ConfirmChallenge_ExpiredCode_RejectsConfirmation()
        {
            DateTime now = DateTime.UtcNow;
            AccountEmailChallengeIssue issue = CreateIssue(now.AddMinutes(-11));
            var store = new MemoryAccountCredentialChallengeStore();
            store.IssueChallenge(issue, 1);

            EmailChallengeConfirmationResult confirmed = store.ConfirmChallenge(Confirmation(issue, now), _ => true);

            Assert.That(confirmed, Is.EqualTo(EmailChallengeConfirmationResult.Expired));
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

            EmailChallengeConfirmationResult confirmed = store.ConfirmChallenge(confirmation, _ => true);

            Assert.That(confirmed, Is.EqualTo(EmailChallengeConfirmationResult.UnavailableCode));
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

            EmailChallengeConfirmationResult confirmed = store.ConfirmChallenge(Confirmation(issue, now), _ => true);

            Assert.That(confirmed, Is.EqualTo(EmailChallengeConfirmationResult.AttemptsExceeded));
        }

        [Test]
        public void ConfirmChallenge_PersistenceFailure_PropagatesStorageException()
        {
            var store = new MemoryAccountCredentialChallengeStore();
            DateTime now = DateTime.UtcNow;
            AccountEmailChallengeIssue issue = CreateIssue(now);
            store.IssueChallenge(issue, 1);

            TestDelegate confirmCode = () => store.ConfirmChallenge(Confirmation(issue, now),
                _ => throw new AccountCredentialStorageException());

            Assert.That(confirmCode, Throws.TypeOf<AccountCredentialStorageException>());
        }

        [Test]
        public void ConfirmChallenge_PreviousPersistenceFailure_AllowsRetry()
        {
            var store = new MemoryAccountCredentialChallengeStore();
            DateTime now = DateTime.UtcNow;
            AccountEmailChallengeIssue issue = CreateIssue(now);
            store.IssueChallenge(issue, 1);
            ExceptionCapture.Capture<AccountCredentialStorageException>(() => store
                .ConfirmChallenge(Confirmation(issue, now), _ => throw new AccountCredentialStorageException()));

            EmailChallengeConfirmationResult result = store.ConfirmChallenge(Confirmation(issue, now), _ => true);

            Assert.That(result, Is.EqualTo(EmailChallengeConfirmationResult.Confirmed));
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

            Parallel.Invoke(() => store.ConfirmChallenge(Confirmation(issue, now), persist),
                () => store.ConfirmChallenge(Confirmation(issue, now), persist));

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

            Parallel.Invoke(() => store.ReplacePassword(new AccountPasswordReplacement
            {
                PasswordResetAuthorizationDigest = Digest("reset-permission")
            }, persist), () => store.ReplacePassword(new AccountPasswordReplacement
            {
                PasswordResetAuthorizationDigest = Digest("reset-permission")
            }, persist));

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
                store.ReplacePassword(new AccountPasswordReplacement
                {
                    PasswordResetAuthorizationDigest = Digest("reset-permission")
                }, _ => throw new AccountCredentialStorageException());
            }
            catch (AccountCredentialStorageException)
            {
            }

            bool hasReusedPermission = store.ReplacePassword(new AccountPasswordReplacement
            {
                PasswordResetAuthorizationDigest = Digest("reset-permission")
            }, _ => true);

            Assert.That(hasReusedPermission, Is.False);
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

            bool hasReplacedPassword = restartedStore.ReplacePassword(new AccountPasswordReplacement
            {
                PasswordResetAuthorizationDigest = Digest("reset-permission")
            }, _ => true);

            Assert.That(hasReplacedPassword, Is.False);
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
