using System;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Application.Models;
using Application.Ports;
using Application.UseCases;
using Infrastructure.Email;
using NSubstitute;
using NUnit.Framework;
using TestSupport;
using TrickTakingMissions.Rules.Rules;

namespace Server.Infrastructure.Email.Tests
{
    [TestFixture]
    public sealed class TestsMemoryAccountCredentialChallengeStore
    {
        private const string DefaultRecipient = "recipient";
        private const string RecipientPrefix = "recipient-";
        private const string AdditionalRecipient = "additional";
        private const string DefaultRequester = "origin";
        private const string ValidVerificationCode = "verification-code";
        private const string WrongVerificationCode = "wrong";
        private const string IncorrectVerificationCode = "incorrect-code";
        private const string ResetPermissionToken = "reset-permission";

        private const int PrimaryAccountUserId = 1;
        private const int SecondaryAccountUserId = 7;
        private const int AdditionalAccountUserId = 100;
        private const int ExpectedSingleWriteCount = 1;
        private const byte DigestMutationMask = 1;

        private const int ExpiredOffsetMinutes = 11;
        private const int ExpiredAgeMinutes = -11;
        private const int WithinCooldownOffsetSeconds = 1;
        private const int ReplacementCooldownOffsetSeconds = 61;
        private const int ConfirmationAfterReplacementSeconds = 62;
        private const int WithinRateWindowMinutes = 6;
        private const int ExpiredRateWindowHours = 2;

        private static AccountCredentialChallengePolicy CreatePolicy()
        {
            ISystemClock systemClock = Substitute.For<ISystemClock>();
            systemClock.UtcNow.Returns(_ => DateTime.UtcNow);
            return new AccountCredentialChallengePolicy(new MemoryAccountCredentialChallengeStore(), systemClock);
        }

        private static byte[] ComputeDigest(string value)
        {
            byte[] digest;
            using (SHA256 hash = SHA256.Create())
            {
                digest = hash.ComputeHash(Encoding.UTF8.GetBytes(value));
            }

            return digest;
        }

        private static AccountEmailChallengeIssue CreateIssue(DateTime now, string recipient = DefaultRecipient,
            byte purpose = AccountCredentialRules.RegistrationVerificationPurpose)
        {
            return new AccountEmailChallengeIssue
            {
                ChallengeId = Guid.NewGuid(),
                RecipientEmailDigest = ComputeDigest(recipient),
                RequesterDigest = ComputeDigest(DefaultRequester),
                VerificationCodeDigest = ComputeDigest(ValidVerificationCode),
                Purpose = purpose,
                RequestedAtUtc = now
            };
        }

        private static AccountEmailChallengeConfirmation CreateConfirmation(AccountEmailChallengeIssue issue,
            DateTime now)
        {
            return new AccountEmailChallengeConfirmation
            {
                ChallengeId = issue.ChallengeId,
                Purpose = issue.Purpose,
                VerificationCodeDigest = ComputeDigest(ValidVerificationCode),
                ResetAuthorizationDigest = ComputeDigest(ResetPermissionToken),
                EvaluatedAtUtc = now
            };
        }

        private static AccountPasswordReplacement CreatePasswordReplacement()
        {
            return new AccountPasswordReplacement
            {
                PasswordResetAuthorizationDigest = ComputeDigest(ResetPermissionToken)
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
            AccountCredentialChallengePolicy store = CreatePolicy();
            store.IssueChallenge(issue, hasAccount ? PrimaryAccountUserId : (int?)null);
            AccountEmailChallengeConfirmation confirmation = CreateConfirmation(issue, now);
            confirmation.VerificationCodeDigest = ComputeDigest(WrongVerificationCode);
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
            AccountCredentialChallengePolicy store = CreatePolicy();
            int? accountUserId = hasAccount ? PrimaryAccountUserId : (int?)null;
            store.IssueChallenge(issue, accountUserId);

            EmailChallengeConfirmationResult result = store.ConfirmChallenge(CreateConfirmation(issue,
                now.AddMinutes(ExpiredOffsetMinutes)), _ => true);

            Assert.That(result, Is.EqualTo(EmailChallengeConfirmationResult.Expired));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ConfirmChallenge_ReplacedCode_ReturnsUnavailableForAnyAccount(bool hasAccount)
        {
            DateTime now = DateTime.UtcNow;
            AccountEmailChallengeIssue issue = CreateIssue(now);
            AccountCredentialChallengePolicy store = CreatePolicy();
            int? accountUserId = hasAccount ? PrimaryAccountUserId : (int?)null;
            store.IssueChallenge(issue, accountUserId);
            AccountEmailChallengeIssue replacement = CreateIssue(now.AddSeconds(ReplacementCooldownOffsetSeconds));
            store.IssueChallenge(replacement, accountUserId);

            EmailChallengeConfirmationResult result = store.ConfirmChallenge(CreateConfirmation(issue,
                now.AddSeconds(ConfirmationAfterReplacementSeconds)), _ => true);

            Assert.That(result, Is.EqualTo(EmailChallengeConfirmationResult.UnavailableCode));
        }

        [Test]
        public void ConfirmChallenge_PersistenceDeclined_ReturnsUnavailable()
        {
            DateTime now = DateTime.UtcNow;
            AccountEmailChallengeIssue issue = CreateIssue(now);
            AccountCredentialChallengePolicy store = CreatePolicy();
            store.IssueChallenge(issue, PrimaryAccountUserId);

            EmailChallengeConfirmationResult result = store.ConfirmChallenge(CreateConfirmation(issue, now),
                _ => false);

            Assert.That(result, Is.EqualTo(EmailChallengeConfirmationResult.Unavailable));
        }

        [Test]
        public void ConfirmChallenge_PreviousPersistenceDeclined_AllowsRetry()
        {
            DateTime now = DateTime.UtcNow;
            AccountEmailChallengeIssue issue = CreateIssue(now);
            AccountCredentialChallengePolicy store = CreatePolicy();
            store.IssueChallenge(issue, PrimaryAccountUserId);
            store.ConfirmChallenge(CreateConfirmation(issue, now), _ => false);

            EmailChallengeConfirmationResult result = store.ConfirmChallenge(CreateConfirmation(issue, now), _ => true);

            Assert.That(result, Is.EqualTo(EmailChallengeConfirmationResult.Confirmed));
        }

        [Test]
        public void ConfirmChallenge_CancelledChallenge_RejectsCode()
        {
            AccountCredentialChallengePolicy store = CreatePolicy();
            DateTime now = DateTime.UtcNow;
            AccountEmailChallengeIssue issue = CreateIssue(now);
            store.IssueChallenge(issue, SecondaryAccountUserId);
            store.CancelChallenge(issue.ChallengeId);

            EmailChallengeConfirmationResult result = store.ConfirmChallenge(CreateConfirmation(issue, now), _ => true);

            Assert.That(result, Is.EqualTo(EmailChallengeConfirmationResult.UnavailableCode));
        }

        [Test]
        public void ConfirmChallenge_CancelledChallenge_DoesNotPersistVerification()
        {
            AccountCredentialChallengePolicy store = CreatePolicy();
            DateTime now = DateTime.UtcNow;
            AccountEmailChallengeIssue issue = CreateIssue(now);
            store.IssueChallenge(issue, SecondaryAccountUserId);
            store.CancelChallenge(issue.ChallengeId);
            bool hasPersisted = false;

            store.ConfirmChallenge(CreateConfirmation(issue, now), _ => hasPersisted = true);

            Assert.That(hasPersisted, Is.False);
        }

        [Test]
        public void IssueChallenge_CancelledPreviousChallenge_PreservesCooldown()
        {
            AccountCredentialChallengePolicy store = CreatePolicy();
            DateTime now = DateTime.UtcNow;
            AccountEmailChallengeIssue issue = CreateIssue(now);
            store.IssueChallenge(issue, SecondaryAccountUserId);
            store.CancelChallenge(issue.ChallengeId);

            AccountEmailChallengeState result = store.IssueChallenge(CreateIssue(now.AddSeconds(
                WithinCooldownOffsetSeconds)), SecondaryAccountUserId);

            Assert.That(result, Is.Null);
        }

        [Test]
        public void ConfirmChallenge_AfterServerRestart_RejectsOldCode()
        {
            DateTime now = DateTime.UtcNow;
            AccountEmailChallengeIssue issue = CreateIssue(now);
            AccountCredentialChallengePolicy originalStore = CreatePolicy();
            originalStore.IssueChallenge(issue, PrimaryAccountUserId);
            AccountCredentialChallengePolicy restartedStore = CreatePolicy();

            EmailChallengeConfirmationResult confirmed = restartedStore.ConfirmChallenge(CreateConfirmation(issue, now),
                _ => true);

            Assert.That(confirmed, Is.EqualTo(EmailChallengeConfirmationResult.UnavailableCode));
        }

        [Test]
        public void IssueChallenge_AfterServerRestart_AllowsNewCodeForSameAccount()
        {
            DateTime now = DateTime.UtcNow;
            AccountCredentialChallengePolicy originalStore = CreatePolicy();
            originalStore.IssueChallenge(CreateIssue(now), PrimaryAccountUserId);
            AccountCredentialChallengePolicy restartedStore = CreatePolicy();

            AccountEmailChallengeState replacement = restartedStore.IssueChallenge(CreateIssue(now),
                PrimaryAccountUserId);

            Assert.That(replacement, Is.Not.Null);
        }

        [Test]
        public void ConfirmChallenge_DigestMutatedOutsideStore_StillAcceptsOriginalCode()
        {
            DateTime now = DateTime.UtcNow;
            AccountEmailChallengeIssue issue = CreateIssue(now);
            AccountCredentialChallengePolicy store = CreatePolicy();
            AccountEmailChallengeState snapshot = store.IssueChallenge(issue, PrimaryAccountUserId);
            issue.VerificationCodeDigest[0] ^= DigestMutationMask;
            snapshot.VerificationCodeDigest[0] ^= DigestMutationMask;

            EmailChallengeConfirmationResult confirmed = store.ConfirmChallenge(CreateConfirmation(issue, now),
                _ => true);

            Assert.That(confirmed, Is.EqualTo(EmailChallengeConfirmationResult.Confirmed));
        }

        [Test]
        public void ConfirmChallenge_ConsumedCode_RejectsSecondConfirmation()
        {
            DateTime now = DateTime.UtcNow;
            AccountEmailChallengeIssue issue = CreateIssue(now);
            AccountCredentialChallengePolicy store = CreatePolicy();
            store.IssueChallenge(issue, PrimaryAccountUserId);
            store.ConfirmChallenge(CreateConfirmation(issue, now), _ => true);

            EmailChallengeConfirmationResult confirmedAgain = store.ConfirmChallenge(CreateConfirmation(issue, now),
                _ => true);

            Assert.That(confirmedAgain, Is.EqualTo(EmailChallengeConfirmationResult.UnavailableCode));
        }

        [Test]
        public void ConfirmChallenge_ExpiredCode_RejectsConfirmation()
        {
            DateTime now = DateTime.UtcNow;
            AccountEmailChallengeIssue issue = CreateIssue(now.AddMinutes(ExpiredAgeMinutes));
            AccountCredentialChallengePolicy store = CreatePolicy();
            store.IssueChallenge(issue, PrimaryAccountUserId);

            EmailChallengeConfirmationResult confirmed = store.ConfirmChallenge(CreateConfirmation(issue, now),
                _ => true);

            Assert.That(confirmed, Is.EqualTo(EmailChallengeConfirmationResult.Expired));
        }

        [Test]
        public void ConfirmChallenge_DifferentPurpose_RejectsConfirmation()
        {
            DateTime now = DateTime.UtcNow;
            AccountEmailChallengeIssue issue = CreateIssue(now);
            AccountCredentialChallengePolicy store = CreatePolicy();
            store.IssueChallenge(issue, PrimaryAccountUserId);
            AccountEmailChallengeConfirmation confirmation = CreateConfirmation(issue, now);
            confirmation.Purpose = AccountCredentialRules.PasswordRecoveryPurpose;

            EmailChallengeConfirmationResult confirmed = store.ConfirmChallenge(confirmation, _ => true);

            Assert.That(confirmed, Is.EqualTo(EmailChallengeConfirmationResult.UnavailableCode));
        }

        [Test]
        public void ConfirmChallenge_AttemptBudgetExhausted_RejectsCorrectCode()
        {
            DateTime now = DateTime.UtcNow;
            AccountEmailChallengeIssue issue = CreateIssue(now);
            AccountCredentialChallengePolicy store = CreatePolicy();
            store.IssueChallenge(issue, PrimaryAccountUserId);
            AccountEmailChallengeConfirmation wrongCode = CreateConfirmation(issue, now);
            wrongCode.VerificationCodeDigest = ComputeDigest(IncorrectVerificationCode);
            for (int attempt = 0; attempt < AccountCredentialRules.MaximumVerificationAttempts; attempt++)
            {
                store.ConfirmChallenge(wrongCode, _ => true);
            }

            EmailChallengeConfirmationResult confirmed = store.ConfirmChallenge(CreateConfirmation(issue, now),
                _ => true);

            Assert.That(confirmed, Is.EqualTo(EmailChallengeConfirmationResult.AttemptsExceeded));
        }

        [Test]
        public void ConfirmChallenge_PersistenceFailure_PropagatesStorageException()
        {
            AccountCredentialChallengePolicy store = CreatePolicy();
            DateTime now = DateTime.UtcNow;
            AccountEmailChallengeIssue issue = CreateIssue(now);
            store.IssueChallenge(issue, PrimaryAccountUserId);

            TestDelegate confirmCode = () => store.ConfirmChallenge(CreateConfirmation(issue, now),
                _ => throw new AccountCredentialStorageException());

            Assert.That(confirmCode, Throws.TypeOf<AccountCredentialStorageException>());
        }

        [Test]
        public void ConfirmChallenge_PreviousPersistenceFailure_AllowsRetry()
        {
            AccountCredentialChallengePolicy store = CreatePolicy();
            DateTime now = DateTime.UtcNow;
            AccountEmailChallengeIssue issue = CreateIssue(now);
            store.IssueChallenge(issue, PrimaryAccountUserId);
            ExceptionCapture.Capture<AccountCredentialStorageException>(() => store
                .ConfirmChallenge(CreateConfirmation(issue, now), _ => throw new AccountCredentialStorageException()));

            EmailChallengeConfirmationResult result = store.ConfirmChallenge(CreateConfirmation(issue, now), _ => true);

            Assert.That(result, Is.EqualTo(EmailChallengeConfirmationResult.Confirmed));
        }

        [Test]
        public void ConfirmChallenge_ConcurrentRequests_PersistsVerificationOnce()
        {
            DateTime now = DateTime.UtcNow;
            AccountEmailChallengeIssue issue = CreateIssue(now);
            AccountCredentialChallengePolicy store = CreatePolicy();
            store.IssueChallenge(issue, PrimaryAccountUserId);
            int writes = 0;
            Func<int, bool> persist = _ => Interlocked.Increment(ref writes) > 0;

            Parallel.Invoke(() => store.ConfirmChallenge(CreateConfirmation(issue, now), persist),
                () => store.ConfirmChallenge(CreateConfirmation(issue, now), persist));

            Assert.That(writes, Is.EqualTo(ExpectedSingleWriteCount));
        }

        [Test]
        public void ConfirmChallenge_RecoveryCode_DoesNotWriteVerificationFlag()
        {
            DateTime now = DateTime.UtcNow;
            AccountEmailChallengeIssue issue = CreateIssue(now, DefaultRecipient,
                AccountCredentialRules.PasswordRecoveryPurpose);
            AccountCredentialChallengePolicy store = CreatePolicy();
            store.IssueChallenge(issue, PrimaryAccountUserId);
            int writes = 0;

            store.ConfirmChallenge(CreateConfirmation(issue, now), _ => Interlocked.Increment(ref writes) > 0);

            Assert.That(writes, Is.Zero);
        }

        [Test]
        public void ReplacePassword_ConcurrentResetRequests_PersistsPasswordOnce()
        {
            DateTime now = DateTime.UtcNow;
            AccountEmailChallengeIssue issue = CreateIssue(now, DefaultRecipient,
                AccountCredentialRules.PasswordRecoveryPurpose);
            AccountCredentialChallengePolicy store = CreatePolicy();
            store.IssueChallenge(issue, PrimaryAccountUserId);
            store.ConfirmChallenge(CreateConfirmation(issue, now), _ => true);
            int writes = 0;
            Func<AccountPasswordReplacement, bool> persist = _ => Interlocked.Increment(ref writes) > 0;

            Parallel.Invoke(() => store.HasReplacedPassword(CreatePasswordReplacement(), persist),
                () => store.HasReplacedPassword(CreatePasswordReplacement(), persist));

            Assert.That(writes, Is.EqualTo(ExpectedSingleWriteCount));
        }

        [Test]
        public void ReplacePassword_PersistenceReplyLost_DoesNotReuseResetPermission()
        {
            DateTime now = DateTime.UtcNow;
            AccountEmailChallengeIssue issue = CreateIssue(now, DefaultRecipient,
                AccountCredentialRules.PasswordRecoveryPurpose);
            AccountCredentialChallengePolicy store = CreatePolicy();
            store.IssueChallenge(issue, PrimaryAccountUserId);
            store.ConfirmChallenge(CreateConfirmation(issue, now), _ => true);
            ExceptionCapture.Capture<AccountCredentialStorageException>(() => store.HasReplacedPassword(
                CreatePasswordReplacement(), _ => throw new AccountCredentialStorageException()));

            bool hasReusedPermission = store.HasReplacedPassword(CreatePasswordReplacement(), _ => true);

            Assert.That(hasReusedPermission, Is.False);
        }

        [Test]
        public void ReplacePassword_AfterServerRestart_RejectsOldResetPermission()
        {
            DateTime now = DateTime.UtcNow;
            AccountEmailChallengeIssue issue = CreateIssue(now, DefaultRecipient,
                AccountCredentialRules.PasswordRecoveryPurpose);
            AccountCredentialChallengePolicy originalStore = CreatePolicy();
            originalStore.IssueChallenge(issue, PrimaryAccountUserId);
            originalStore.ConfirmChallenge(CreateConfirmation(issue, now), _ => true);
            AccountCredentialChallengePolicy restartedStore = CreatePolicy();

            bool hasReplacedPassword = restartedStore.HasReplacedPassword(CreatePasswordReplacement(), _ => true);

            Assert.That(hasReplacedPassword, Is.False);
        }

        [Test]
        public void IssueChallenge_DuringResendCooldown_RejectsAdditionalCode()
        {
            DateTime now = DateTime.UtcNow;
            AccountCredentialChallengePolicy store = CreatePolicy();
            store.IssueChallenge(CreateIssue(now), PrimaryAccountUserId);

            AccountEmailChallengeState additional = store.IssueChallenge(CreateIssue(now), PrimaryAccountUserId);

            Assert.That(additional, Is.Null);
        }

        [Test]
        public void IssueChallenge_EmailHourlyBudgetExceeded_RejectsAdditionalCode()
        {
            DateTime now = DateTime.UtcNow;
            AccountCredentialChallengePolicy store = CreatePolicy();
            for (int request = 0; request < AccountCredentialRules.MaximumRequestsPerEmailHour; request++)
            {
                store.IssueChallenge(CreateIssue(now.AddMinutes(request)), PrimaryAccountUserId);
            }

            AccountEmailChallengeState additional = store.IssueChallenge(CreateIssue(now.AddMinutes(
                WithinRateWindowMinutes)), PrimaryAccountUserId);

            Assert.That(additional, Is.Null);
        }

        [Test]
        public void IssueChallenge_OriginBudgetExceeded_RejectsAdditionalRecipient()
        {
            DateTime now = DateTime.UtcNow;
            AccountCredentialChallengePolicy store = CreatePolicy();
            for (int request = 0; request < AccountCredentialRules.MaximumRequestsPerOriginTenMinutes; request++)
            {
                store.IssueChallenge(CreateIssue(now, RecipientPrefix + request), request + 1);
            }

            AccountEmailChallengeState additional = store.IssueChallenge(CreateIssue(now, AdditionalRecipient),
                AdditionalAccountUserId);

            Assert.That(additional, Is.Null);
        }

        [Test]
        public void IssueChallenge_RateWindowExpired_AllowsFreshRequest()
        {
            DateTime now = DateTime.UtcNow;
            AccountCredentialChallengePolicy store = CreatePolicy();
            for (int request = 0; request < AccountCredentialRules.MaximumRequestsPerEmailHour; request++)
            {
                store.IssueChallenge(CreateIssue(now.AddMinutes(request)), PrimaryAccountUserId);
            }

            AccountEmailChallengeState additional = store.IssueChallenge(CreateIssue(now.AddHours(
                ExpiredRateWindowHours)), PrimaryAccountUserId);

            Assert.That(additional, Is.Not.Null);
        }
    }
}
