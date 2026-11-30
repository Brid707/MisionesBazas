using System.Collections.Generic;
using System.Linq;
using System;
using Application.Models;
using Application.Ports;
using TrickTakingMissions.Rules.Rules;

namespace Infrastructure.Email
{
    /// <summary>
    /// Keeps temporary credential state bounded and serializes account mutations without a global SQL lock.
    /// </summary>
    public sealed class MemoryAccountCredentialChallengeStore : IAccountCredentialChallengeStore
    {
        private const int MaximumStoredChallenges = 2048;
        private const int MaximumStoredResetAuthorizations = 1024;
        private const int AccountSynchronizationSlotCount = 64;
        private readonly object _stateLock = new object ();
        private readonly object[] _accountLocks = Enumerable.Range(0, AccountSynchronizationSlotCount).Select(_ =>
            new object ()).ToArray();
        private readonly Dictionary<Guid, AccountEmailChallengeState> _challenges = new Dictionary<Guid,
            AccountEmailChallengeState>();
        private readonly Dictionary<string,
            AccountPasswordResetAuthorizationState> _resetAuthorizations = new Dictionary<string,
            AccountPasswordResetAuthorizationState>(StringComparer.Ordinal);
        public AccountEmailChallengeState IssueChallenge(AccountEmailChallengeIssue issue, int? accountUserId)
        {
            AccountEmailChallengeState issuedChallenge = null;
            lock (AccountLock(accountUserId.GetValueOrDefault()))
            {
                lock (_stateLock)
                {
                    RemoveExpiredEntries(issue.RequestedAtUtc);
                    if (CanIssueChallenge(issue))
                    {
                        InvalidatePreviousChallenges(issue);
                        AccountEmailChallengeState storedChallenge = CreateChallenge(issue, accountUserId);
                        _challenges.Add(issue.ChallengeId, storedChallenge);
                        issuedChallenge = CopyChallenge(storedChallenge);
                    }
                }
            }

            return issuedChallenge;
        }

        private bool CanIssueChallenge(AccountEmailChallengeIssue issue)
        {
            bool hasCapacity = _challenges.Count < MaximumStoredChallenges && !_challenges.ContainsKey(
                issue.ChallengeId);
            IEnumerable<AccountEmailChallengeState> recipientRequests =
                _challenges.Values.Where(challenge => IsRequestedRecipient(challenge, issue));
            bool isEmailAllowed = recipientRequests.Count() < AccountCredentialRules.MaximumRequestsPerEmailHour &&
                !recipientRequests.Any(challenge => challenge.NextResendAllowedAtUtc > issue.RequestedAtUtc);
            int originRequestCount =
                _challenges.Values.Count(challenge => IsRequestedOriginWithinWindow(challenge, issue));
            return hasCapacity && isEmailAllowed &&
                originRequestCount < AccountCredentialRules.MaximumRequestsPerOriginTenMinutes;
        }

        private static bool IsRequestedRecipient(AccountEmailChallengeState challenge, AccountEmailChallengeIssue issue)
        {
            return DigestsMatch(challenge.RecipientEmailDigest, issue.RecipientEmailDigest);
        }

        private static bool IsRequestedOriginWithinWindow(AccountEmailChallengeState challenge,
            AccountEmailChallengeIssue issue)
        {
            return challenge.CreatedAtUtc >
                issue.RequestedAtUtc.AddMinutes(-AccountCredentialRules.OriginRequestWindowMinutes) && DigestsMatch(
                challenge.RequesterDigest, issue.RequesterDigest);
        }

        private static bool IsRequestedRecipientAndPurpose(AccountEmailChallengeState challenge,
            AccountEmailChallengeIssue issue)
        {
            return challenge.Purpose == issue.Purpose && IsRequestedRecipient(challenge, issue);
        }

        private void InvalidatePreviousChallenges(AccountEmailChallengeIssue issue)
        {
            foreach (AccountEmailChallengeState challenge in _challenges.Values.Where(challenge =>
                IsRequestedRecipientAndPurpose(challenge, issue)))
            {
                challenge.IsConsumed = true;
            }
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

        public void CancelChallenge(Guid challengeId)
        {
            lock (_stateLock)
            {
                if (_challenges.TryGetValue(challengeId, out AccountEmailChallengeState challenge))
                {
                    // Preserve rate-limit history even when the email queue rejects this challenge.
                    challenge.IsConsumed = true;
                }
            }
        }

        public bool ConfirmChallenge(AccountEmailChallengeConfirmation confirmation, Func<int, bool> markEmailVerified)
        {
            bool isConfirmed = false;
            AccountEmailChallengeState challenge = ReadChallenge(confirmation.ChallengeId);
            if (challenge?.AccountUserId != null)
            {
                lock (AccountLock(challenge.AccountUserId.Value))
                {
                    isConfirmed = ConfirmForAccount(challenge, confirmation, markEmailVerified);
                }
            }

            return isConfirmed;
        }

        private AccountEmailChallengeState ReadChallenge(Guid challengeId)
        {
            AccountEmailChallengeState challenge;
            lock (_stateLock)
            {
                _challenges.TryGetValue(challengeId, out challenge);
            }

            return challenge;
        }

        private bool ConfirmForAccount(AccountEmailChallengeState challenge,
            AccountEmailChallengeConfirmation confirmation, Func<int, bool> markEmailVerified)
        {
            bool isValid;
            lock (_stateLock)
            {
                isValid = IsConfirmationValid(challenge, confirmation);
            }

            bool isConfirmed = isValid && (
                confirmation.Purpose != AccountCredentialRules.RegistrationVerificationPurpose || markEmailVerified(
                challenge.AccountUserId.Value));
            if (isConfirmed)
            {
                lock (_stateLock)
                {
                    ConsumeChallenge(challenge, confirmation);
                }
            }

            return isConfirmed;
        }

        private bool IsConfirmationValid(AccountEmailChallengeState challenge,
            AccountEmailChallengeConfirmation confirmation)
        {
            bool isValid = !challenge.IsConsumed && challenge.Purpose == confirmation.Purpose &&
                challenge.ExpiresAtUtc > confirmation.EvaluatedAtUtc && challenge.RemainingVerificationAttempts > 0;
            if (isValid)
            {
                isValid = DigestsMatch(challenge.VerificationCodeDigest, confirmation.VerificationCodeDigest);
                if (!isValid)
                {
                    challenge.RemainingVerificationAttempts--;
                }
            }

            if (isValid && confirmation.Purpose == AccountCredentialRules.PasswordRecoveryPurpose)
            {
                RemoveExpiredAuthorizations(confirmation.EvaluatedAtUtc);
                isValid = _resetAuthorizations.Count < MaximumStoredResetAuthorizations &&
                    !_resetAuthorizations.ContainsKey(Convert.ToBase64String(confirmation.ResetAuthorizationDigest));
            }

            return isValid;
        }

        private void ConsumeChallenge(AccountEmailChallengeState challenge,
            AccountEmailChallengeConfirmation confirmation)
        {
            challenge.IsConsumed = true;
            if (confirmation.Purpose == AccountCredentialRules.PasswordRecoveryPurpose)
            {
                _resetAuthorizations.Add(Convert.ToBase64String(confirmation.ResetAuthorizationDigest),
                    new AccountPasswordResetAuthorizationState { AccountUserId = challenge.AccountUserId.Value,
                    ExpiresAtUtc = confirmation.EvaluatedAtUtc.AddMinutes(
                    AccountCredentialRules.ResetAuthorizationLifetimeMinutes) });
            }
        }

        public bool ReplacePassword(AccountPasswordReplacement replacement, Func<AccountPasswordReplacement,
            bool> persistReplacement)
        {
            bool isReplaced = false;
            int accountUserId = ResolveReplacementAccount(replacement);
            if (accountUserId > 0)
            {
                lock (AccountLock(accountUserId))
                {
                    isReplaced = ReplaceForAccount(replacement, persistReplacement, accountUserId);
                }
            }

            return isReplaced;
        }

        private int ResolveReplacementAccount(AccountPasswordReplacement replacement)
        {
            int accountUserId = replacement.PasswordResetAuthorizationDigest == null ? replacement.AccountUserId : 0;
            if (accountUserId == 0 && replacement.PasswordResetAuthorizationDigest != null)
            {
                lock (_stateLock)
                {
                    string digest = Convert.ToBase64String(replacement.PasswordResetAuthorizationDigest);
                    if (_resetAuthorizations.TryGetValue(digest,
                        out AccountPasswordResetAuthorizationState authorization) &&
                        authorization.ExpiresAtUtc > DateTime.UtcNow)
                    {
                        accountUserId = authorization.AccountUserId;
                    }
                }
            }

            return accountUserId;
        }

        private bool ReplaceForAccount(AccountPasswordReplacement replacement, Func<AccountPasswordReplacement,
            bool> persistReplacement, int accountUserId)
        {
            bool isReplaced = false;
            if (ResolveReplacementAccount(replacement) == accountUserId)
            {
                replacement.AccountUserId = accountUserId;
                if (replacement.PasswordResetAuthorizationDigest != null)
                {
                    // A lost SQL reply must never leave a reset permission reusable.
                    InvalidateRecoveryForAccount(accountUserId);
                }

                isReplaced = persistReplacement(replacement);
                if (isReplaced && replacement.PasswordResetAuthorizationDigest == null)
                {
                    InvalidateRecoveryForAccount(accountUserId);
                }
            }

            return isReplaced;
        }

        private void InvalidateRecoveryForAccount(int accountUserId)
        {
            lock (_stateLock)
            {
                InvalidateAccountRecovery(accountUserId);
            }
        }

        private void InvalidateAccountRecovery(int accountUserId)
        {
            foreach (string digest in _resetAuthorizations.Where(entry =>
                entry.Value.AccountUserId == accountUserId).Select(entry => entry.Key).ToArray())
            {
                _resetAuthorizations.Remove(digest);
            }

            foreach (AccountEmailChallengeState challenge in _challenges.Values.Where(challenge =>
                challenge.AccountUserId == accountUserId &&
                challenge.Purpose == AccountCredentialRules.PasswordRecoveryPurpose))
            {
                challenge.IsConsumed = true;
            }
        }

        private void RemoveExpiredEntries(DateTime now)
        {
            foreach (Guid challengeId in _challenges.Where(entry => entry.Value.CreatedAtUtc <= now.AddHours(
                -1)).Select(entry => entry.Key).ToArray())
            {
                _challenges.Remove(challengeId);
            }

            RemoveExpiredAuthorizations(now);
        }

        private void RemoveExpiredAuthorizations(DateTime now)
        {
            foreach (string digest in _resetAuthorizations.Where(entry => entry.Value.ExpiresAtUtc <= now).Select(
                entry => entry.Key).ToArray())
            {
                _resetAuthorizations.Remove(digest);
            }
        }

        private object AccountLock(int accountUserId)
        {
            return _accountLocks[accountUserId % AccountSynchronizationSlotCount];
        }

        private static bool DigestsMatch(byte[] expected, byte[] supplied)
        {
            int difference = expected.Length ^ supplied.Length;
            for (int index = 0; index < Math.Min(expected.Length, supplied.Length); index++)
            {
                difference |= expected[index] ^ supplied[index];
            }

            return difference == 0;
        }
    }
}
