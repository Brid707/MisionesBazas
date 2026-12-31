using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using Application.Models;
using Application.Ports;

namespace Server.Application.Tests
{
    /// <summary>
    /// Keeps credential state in memory for a single test, without the capacity or expiration of the real adapter.
    /// </summary>
    internal sealed class FakeAccountCredentialChallengeStore : IAccountCredentialChallengeStore
    {
        private readonly object _stateLock = new object();
        private readonly ConcurrentDictionary<int, object> _accountLocks = new ConcurrentDictionary<int, object>();
        private readonly Dictionary<Guid, AccountEmailChallengeState> _challenges =
            new Dictionary<Guid, AccountEmailChallengeState>();
        private readonly Dictionary<string, AccountPasswordResetAuthorizationState> _resetAuthorizations =
            new Dictionary<string, AccountPasswordResetAuthorizationState>(StringComparer.Ordinal);

        public T ExecuteUnderAccountLock<T>(int accountUserId, Func<T> operation)
        {
            T result;
            lock (_accountLocks.GetOrAdd(accountUserId, _ => new object()))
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
            // Entries live only as long as the test, so nothing expires.
        }

        public void PurgeExpiredAuthorizations(DateTime authorizationCutoffUtc)
        {
            // Entries live only as long as the test, so nothing expires.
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
            return true;
        }

        public void AddChallenge(AccountEmailChallengeState challenge)
        {
            _challenges.Add(challenge.ChallengeId, challenge);
        }

        public bool HasResetAuthorizationCapacity(string authorizationDigestKey)
        {
            return true;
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
            string[] accountDigestKeys = _resetAuthorizations.Where(entry => entry.Value.AccountUserId == accountUserId)
                .Select(entry => entry.Key).ToArray();
            foreach (string digestKey in accountDigestKeys)
            {
                _resetAuthorizations.Remove(digestKey);
            }
        }
    }
}
