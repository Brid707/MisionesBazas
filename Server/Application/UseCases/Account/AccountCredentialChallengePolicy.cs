using System;
using System.Collections.Generic;
using System.Linq;
using Application.Models;
using Application.Ports;
using TrickTakingMissions.Rules.Rules;

namespace Application.UseCases
{
    /// <summary>Applies rate-limiting, attempt tracking and single-use reset policies over challenge storage.</summary>
    public sealed class AccountCredentialChallengePolicy
    {
        private const int ChallengeHistoryWindowHours = 1;
        private const int ZeroRemainingAttempts = 0;
        private const int UnassignedAccountUserId = 0;
        private const int ZeroDigestDifference = 0;

        private readonly IAccountCredentialChallengeStore _store;
        private readonly ISystemClock _systemClock;

        public AccountCredentialChallengePolicy(IAccountCredentialChallengeStore store, ISystemClock systemClock)
        {
            _store = store;
            _systemClock = systemClock;
        }

        public AccountEmailChallengeState IssueChallenge(AccountEmailChallengeIssue issue, int? accountUserId)
        {
            return _store.ExecuteUnderAccountLock(accountUserId.GetValueOrDefault(),
                () => _store.ExecuteUnderStateLock(() => IssueChallengeUnderStateLock(issue, accountUserId)));
        }

        public void CancelChallenge(Guid challengeId)
        {
            _store.ExecuteUnderStateLock(() => CancelChallengeUnderStateLock(challengeId));
        }

        public EmailChallengeConfirmationResult ConfirmChallenge(AccountEmailChallengeConfirmation confirmation,
            Func<int, bool> markEmailVerified)
        {
            EmailChallengeConfirmationResult result = EmailChallengeConfirmationResult.UnavailableCode;
            AccountEmailChallengeState challenge = _store.ExecuteUnderStateLock(
                () => _store.FindChallenge(confirmation.ChallengeId));
            if (challenge != null)
            {
                result = _store.ExecuteUnderAccountLock(challenge.AccountUserId.GetValueOrDefault(),
                    () => ConfirmForAccount(challenge, confirmation, markEmailVerified));
            }

            return result;
        }

        public bool HasReplacedPassword(AccountPasswordReplacement replacement,
            Func<AccountPasswordReplacement, bool> persistReplacement)
        {
            bool isReplaced = false;
            int accountUserId = ResolveReplacementAccount(replacement);
            if (accountUserId > UnassignedAccountUserId)
            {
                isReplaced = _store.ExecuteUnderAccountLock(accountUserId,
                    () => HasReplacedForAccount(replacement, persistReplacement, accountUserId));
            }

            return isReplaced;
        }

        private AccountEmailChallengeState IssueChallengeUnderStateLock(AccountEmailChallengeIssue issue,
            int? accountUserId)
        {
            AccountEmailChallengeState issuedChallenge = null;
            DateTime challengeCutoffUtc = issue.RequestedAtUtc.AddHours(-ChallengeHistoryWindowHours);
            _store.PurgeExpiredEntries(challengeCutoffUtc, issue.RequestedAtUtc);
            if (CanIssueChallenge(issue))
            {
                InvalidatePreviousChallenges(issue);
                AccountEmailChallengeState storedChallenge = CreateChallenge(issue, accountUserId);
                _store.AddChallenge(storedChallenge);
                issuedChallenge = CopyChallenge(storedChallenge);
            }

            return issuedChallenge;
        }

        private void CancelChallengeUnderStateLock(Guid challengeId)
        {
            AccountEmailChallengeState challenge = _store.FindChallenge(challengeId);
            if (challenge != null)
            {
                challenge.IsConsumed = true;
            }
        }

        private bool CanIssueChallenge(AccountEmailChallengeIssue issue)
        {
            bool hasCapacity = _store.HasChallengeCapacity(issue.ChallengeId);
            IReadOnlyCollection<AccountEmailChallengeState> challenges = _store.GetChallengesSnapshot();
            IEnumerable<AccountEmailChallengeState> recipientRequests =
                challenges.Where(challenge => IsRequestedRecipient(challenge, issue));
            bool isEmailAllowed = recipientRequests.Count() < AccountCredentialRules.MaximumRequestsPerEmailHour &&
                !recipientRequests.Any(challenge => challenge.NextResendAllowedAtUtc > issue.RequestedAtUtc);
            int originRequestCount =
                challenges.Count(challenge => IsRequestedOriginWithinWindow(challenge, issue));
            return hasCapacity && isEmailAllowed &&
                originRequestCount < AccountCredentialRules.MaximumRequestsPerOriginTenMinutes;
        }

        private void InvalidatePreviousChallenges(AccountEmailChallengeIssue issue)
        {
            IReadOnlyCollection<AccountEmailChallengeState> challenges = _store.GetChallengesSnapshot();
            foreach (AccountEmailChallengeState challenge in challenges.Where(
                challenge => IsRequestedRecipientAndPurpose(challenge, issue)))
            {
                challenge.IsConsumed = true;
            }
        }

        private EmailChallengeConfirmationResult ConfirmForAccount(AccountEmailChallengeState challenge,
            AccountEmailChallengeConfirmation confirmation, Func<int, bool> markEmailVerified)
        {
            EmailChallengeConfirmationResult result = _store.ExecuteUnderStateLock(
                () => EvaluateConfirmation(challenge, confirmation));

            if (result == EmailChallengeConfirmationResult.Confirmed)
            {
                bool isPersisted = confirmation.Purpose != AccountCredentialRules.RegistrationVerificationPurpose ||
                    markEmailVerified(challenge.AccountUserId.Value);
                result = isPersisted
                    ? EmailChallengeConfirmationResult.Confirmed
                    : EmailChallengeConfirmationResult.Unavailable;
                if (isPersisted)
                {
                    _store.ExecuteUnderStateLock(() => ConsumeChallenge(challenge, confirmation));
                }
            }

            return result;
        }

        private EmailChallengeConfirmationResult EvaluateConfirmation(AccountEmailChallengeState challenge,
            AccountEmailChallengeConfirmation confirmation)
        {
            EmailChallengeConfirmationResult result = EmailChallengeConfirmationResult.UnavailableCode;
            if (!challenge.IsConsumed && challenge.Purpose == confirmation.Purpose)
            {
                result = EmailChallengeConfirmationResult.Expired;
                if (challenge.ExpiresAtUtc > confirmation.EvaluatedAtUtc)
                {
                    result = EvaluateActiveCode(challenge, confirmation);
                }
            }

            return result;
        }

        private EmailChallengeConfirmationResult EvaluateActiveCode(AccountEmailChallengeState challenge,
            AccountEmailChallengeConfirmation confirmation)
        {
            EmailChallengeConfirmationResult result = EmailChallengeConfirmationResult.AttemptsExceeded;
            if (challenge.RemainingVerificationAttempts > ZeroRemainingAttempts)
            {
                bool isMatch = AreDigestsEqual(challenge.VerificationCodeDigest, confirmation.VerificationCodeDigest);
                if (!isMatch || !challenge.AccountUserId.HasValue)
                {
                    challenge.RemainingVerificationAttempts--;
                    result = challenge.RemainingVerificationAttempts == ZeroRemainingAttempts
                        ? EmailChallengeConfirmationResult.AttemptsExceeded
                        : EmailChallengeConfirmationResult.InvalidCode;
                }
                else
                {
                    result = EvaluateAuthorizationCapacity(confirmation);
                }
            }

            return result;
        }

        private EmailChallengeConfirmationResult EvaluateAuthorizationCapacity(
            AccountEmailChallengeConfirmation confirmation)
        {
            bool hasCapacity = true;
            if (confirmation.Purpose == AccountCredentialRules.PasswordRecoveryPurpose)
            {
                _store.PurgeExpiredAuthorizations(confirmation.EvaluatedAtUtc);
                string digestKey = Convert.ToBase64String(confirmation.ResetAuthorizationDigest);
                hasCapacity = _store.HasResetAuthorizationCapacity(digestKey);
            }

            return hasCapacity
                ? EmailChallengeConfirmationResult.Confirmed
                : EmailChallengeConfirmationResult.Unavailable;
        }

        private void ConsumeChallenge(AccountEmailChallengeState challenge,
            AccountEmailChallengeConfirmation confirmation)
        {
            challenge.IsConsumed = true;
            if (confirmation.Purpose == AccountCredentialRules.PasswordRecoveryPurpose)
            {
                string digestKey = Convert.ToBase64String(confirmation.ResetAuthorizationDigest);
                AccountPasswordResetAuthorizationState authorization = new AccountPasswordResetAuthorizationState
                {
                    AccountUserId = challenge.AccountUserId.Value,
                    ExpiresAtUtc = confirmation.EvaluatedAtUtc.AddMinutes(
                        AccountCredentialRules.ResetAuthorizationLifetimeMinutes)
                };
                _store.AddResetAuthorization(digestKey, authorization);
            }
        }

        private int ResolveReplacementAccount(AccountPasswordReplacement replacement)
        {
            int accountUserId = replacement.PasswordResetAuthorizationDigest == null
                ? replacement.AccountUserId
                : UnassignedAccountUserId;
            if (accountUserId == UnassignedAccountUserId && replacement.PasswordResetAuthorizationDigest != null)
            {
                accountUserId = _store.ExecuteUnderStateLock(
                    () => FindActiveAuthorizationUserId(replacement.PasswordResetAuthorizationDigest));
            }

            return accountUserId;
        }

        private int FindActiveAuthorizationUserId(byte[] resetAuthorizationDigest)
        {
            int accountUserId = UnassignedAccountUserId;
            string digestKey = Convert.ToBase64String(resetAuthorizationDigest);
            AccountPasswordResetAuthorizationState authorization = _store.FindResetAuthorization(digestKey);
            if (authorization != null && authorization.ExpiresAtUtc > _systemClock.UtcNow)
            {
                accountUserId = authorization.AccountUserId;
            }

            return accountUserId;
        }

        private bool HasReplacedForAccount(AccountPasswordReplacement replacement,
            Func<AccountPasswordReplacement, bool> persistReplacement, int accountUserId)
        {
            bool isReplaced = false;
            if (ResolveReplacementAccount(replacement) == accountUserId)
            {
                replacement.AccountUserId = accountUserId;
                if (replacement.PasswordResetAuthorizationDigest != null)
                {
                    _store.ExecuteUnderStateLock(() => InvalidateAccountRecovery(accountUserId));
                }

                isReplaced = persistReplacement(replacement);
                if (isReplaced && replacement.PasswordResetAuthorizationDigest == null)
                {
                    _store.ExecuteUnderStateLock(() => InvalidateAccountRecovery(accountUserId));
                }
            }

            return isReplaced;
        }

        private void InvalidateAccountRecovery(int accountUserId)
        {
            _store.RemoveResetAuthorizationsForAccount(accountUserId);
            IReadOnlyCollection<AccountEmailChallengeState> challenges = _store.GetChallengesSnapshot();
            foreach (AccountEmailChallengeState challenge in challenges.Where(
                challenge => IsAccountRecoveryChallenge(challenge, accountUserId)))
            {
                challenge.IsConsumed = true;
            }
        }

        private static bool IsAccountRecoveryChallenge(AccountEmailChallengeState challenge, int accountUserId)
        {
            return challenge.AccountUserId == accountUserId &&
                challenge.Purpose == AccountCredentialRules.PasswordRecoveryPurpose;
        }

        private static bool IsRequestedRecipient(AccountEmailChallengeState challenge,
            AccountEmailChallengeIssue issue)
        {
            return AreDigestsEqual(challenge.RecipientEmailDigest, issue.RecipientEmailDigest);
        }

        private static bool IsRequestedOriginWithinWindow(AccountEmailChallengeState challenge,
            AccountEmailChallengeIssue issue)
        {
            return challenge.CreatedAtUtc >
                issue.RequestedAtUtc.AddMinutes(-AccountCredentialRules.OriginRequestWindowMinutes) &&
                AreDigestsEqual(challenge.RequesterDigest, issue.RequesterDigest);
        }

        private static bool IsRequestedRecipientAndPurpose(AccountEmailChallengeState challenge,
            AccountEmailChallengeIssue issue)
        {
            return challenge.Purpose == issue.Purpose && IsRequestedRecipient(challenge, issue);
        }

        private static AccountEmailChallengeState CreateChallenge(AccountEmailChallengeIssue issue, int? userId)
        {
            return new AccountEmailChallengeState
            {
                ChallengeId = issue.ChallengeId,
                AccountUserId = userId,
                Purpose = issue.Purpose,
                RecipientEmailDigest = (byte[])issue.RecipientEmailDigest.Clone(),
                RequesterDigest = (byte[])issue.RequesterDigest.Clone(),
                VerificationCodeDigest = (byte[])issue.VerificationCodeDigest.Clone(),
                CreatedAtUtc = issue.RequestedAtUtc,
                ExpiresAtUtc = issue.RequestedAtUtc.AddMinutes(AccountCredentialRules.VerificationLifetimeMinutes),
                NextResendAllowedAtUtc = issue.RequestedAtUtc.AddSeconds(AccountCredentialRules.ResendCooldownSeconds),
                RemainingVerificationAttempts = AccountCredentialRules.MaximumVerificationAttempts
            };
        }

        private static AccountEmailChallengeState CopyChallenge(AccountEmailChallengeState challenge)
        {
            return new AccountEmailChallengeState
            {
                ChallengeId = challenge.ChallengeId,
                AccountUserId = challenge.AccountUserId,
                Purpose = challenge.Purpose,
                RecipientEmailDigest = (byte[])challenge.RecipientEmailDigest.Clone(),
                RequesterDigest = (byte[])challenge.RequesterDigest.Clone(),
                VerificationCodeDigest = (byte[])challenge.VerificationCodeDigest.Clone(),
                CreatedAtUtc = challenge.CreatedAtUtc,
                ExpiresAtUtc = challenge.ExpiresAtUtc,
                NextResendAllowedAtUtc = challenge.NextResendAllowedAtUtc,
                RemainingVerificationAttempts = challenge.RemainingVerificationAttempts,
                IsConsumed = challenge.IsConsumed
            };
        }

        private static bool AreDigestsEqual(byte[] expected, byte[] supplied)
        {
            int difference = expected.Length ^ supplied.Length;
            for (int index = ZeroDigestDifference; index < Math.Min(expected.Length, supplied.Length); index++)
            {
                difference |= expected[index] ^ supplied[index];
            }

            return difference == ZeroDigestDifference;
        }
    }
}
