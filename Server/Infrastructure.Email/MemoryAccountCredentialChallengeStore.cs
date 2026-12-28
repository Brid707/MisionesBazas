using System;
using System.Collections.Generic;
using System.Linq;
using Application.Models;
using Application.Ports;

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
        private const int FirstAccountSlotIndex = 0;

        private readonly object _stateLock = new object();
        private readonly object[] _accountLocks = Enumerable.Range(FirstAccountSlotIndex,
            AccountSynchronizationSlotCount).Select(_ => new object()).ToArray();
        private readonly Dictionary<Guid, AccountEmailChallengeState> _challenges =
            new Dictionary<Guid, AccountEmailChallengeState>();
        private readonly Dictionary<string, AccountPasswordResetAuthorizationState> _resetAuthorizations =
            new Dictionary<string, AccountPasswordResetAuthorizationState>(StringComparer.Ordinal);

        public T ExecuteUnderAccountLock<T>(int accountUserId, Func<T> operation)
        {
            T result;
            lock (GetAccountLock(accountUserId))
            {
                result = operation();
            }

            return result;
        }

        public T ExecuteUnderStateLock<T>(Func<T> operation)
        {
            T result;
            lock (_stateLock)
            {
                result = operation();
            }

            return result;
        }

        public void ExecuteUnderStateLock(Action operation)
        {
            lock (_stateLock)
            {
                operation();
            }
        }

        public void PurgeExpiredEntries(DateTime challengeCutoffUtc, DateTime authorizationCutoffUtc)
        {
            foreach (Guid challengeId in _challenges.Where(entry => entry.Value.CreatedAtUtc <= challengeCutoffUtc)
                .Select(entry => entry.Key).ToArray())
            {
                _challenges.Remove(challengeId);
            }

            PurgeExpiredAuthorizations(authorizationCutoffUtc);
        }

        public void PurgeExpiredAuthorizations(DateTime authorizationCutoffUtc)
        {
            foreach (string digest in _resetAuthorizations.Where(
                entry => entry.Value.ExpiresAtUtc <= authorizationCutoffUtc).Select(entry => entry.Key).ToArray())
            {
                _resetAuthorizations.Remove(digest);
            }
        }

        public IReadOnlyCollection<AccountEmailChallengeState> GetChallengesSnapshot()
        {
            return _challenges.Values.ToArray();
        }

        public AccountEmailChallengeState FindChallenge(Guid challengeId)
        {
            _challenges.TryGetValue(challengeId, out AccountEmailChallengeState challenge);
            return challenge;
        }

        public bool HasChallengeCapacity(Guid challengeId)
        {
            return _challenges.Count < MaximumStoredChallenges && !_challenges.ContainsKey(challengeId);
        }

        public void AddChallenge(AccountEmailChallengeState challenge)
        {
            _challenges.Add(challenge.ChallengeId, challenge);
        }

        public bool HasResetAuthorizationCapacity(string authorizationDigestKey)
        {
            return _resetAuthorizations.Count < MaximumStoredResetAuthorizations &&
                !_resetAuthorizations.ContainsKey(authorizationDigestKey);
        }

        public void AddResetAuthorization(string authorizationDigestKey,
            AccountPasswordResetAuthorizationState authorization)
        {
            _resetAuthorizations.Add(authorizationDigestKey, authorization);
        }

        public AccountPasswordResetAuthorizationState FindResetAuthorization(string authorizationDigestKey)
        {
            _resetAuthorizations.TryGetValue(authorizationDigestKey,
                out AccountPasswordResetAuthorizationState authorization);
            return authorization;
        }

        public void RemoveResetAuthorizationsForAccount(int accountUserId)
        {
            foreach (string digest in _resetAuthorizations.Where(
                entry => entry.Value.AccountUserId == accountUserId).Select(entry => entry.Key).ToArray())
            {
                _resetAuthorizations.Remove(digest);
            }
        }

        private object GetAccountLock(int accountUserId)
        {
            int slotIndex = Math.Abs(accountUserId % AccountSynchronizationSlotCount);
            return _accountLocks[slotIndex];
        }
    }
}
