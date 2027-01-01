using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using Application.Ports;

namespace Services.Security
{
    /// <summary>Stores unpredictable account tokens in server memory; server restarts require a new login.</summary>
    public sealed class AuthenticatedAccountSessionRegistry : IAuthenticatedAccountSessionRegistry
    {
        private const int AccountSessionLifetimeHours = 12;
        private readonly ConcurrentDictionary<string, AuthenticatedAccountSession> _authenticatedAccountSessions =
            new ConcurrentDictionary<string, AuthenticatedAccountSession>(StringComparer.Ordinal);

        public string CreateAccountSession(int accountUserId, string username)
        {
            RemoveExpiredAccountSessions();
            string accountSessionToken = SessionTokenGenerator.CreateToken();
            _authenticatedAccountSessions[accountSessionToken] = new AuthenticatedAccountSession
            {
                AccountUserId = accountUserId,
                Username = username,
                AccountSessionExpiresAtUtc = DateTime.UtcNow.AddHours(AccountSessionLifetimeHours)
            };
            return accountSessionToken;
        }

        public int ResolveAccountUserId(string accountSessionToken)
        {
            int accountUserId = 0;
            if (!string.IsNullOrEmpty(accountSessionToken) &&
                _authenticatedAccountSessions.TryGetValue(accountSessionToken,
                    out AuthenticatedAccountSession accountSession))
            {
                if (accountSession.AccountSessionExpiresAtUtc > DateTime.UtcNow)
                {
                    accountUserId = accountSession.AccountUserId;
                }
                else
                {
                    _authenticatedAccountSessions.TryRemove(accountSessionToken, out AuthenticatedAccountSession _);
                }
            }

            return accountUserId;
        }

        public string FindActiveUsername(int accountUserId)
        {
            DateTime evaluatedAtUtc = DateTime.UtcNow;
            return _authenticatedAccountSessions.Values
                .Where(accountSession => accountSession.AccountUserId == accountUserId)
                .Where(accountSession => accountSession.AccountSessionExpiresAtUtc > evaluatedAtUtc)
                .Select(accountSession => accountSession.Username)
                .FirstOrDefault();
        }

        public void RevokeAccountSessions(int accountUserId)
        {
            foreach (KeyValuePair<string, AuthenticatedAccountSession> accountSession in _authenticatedAccountSessions)
            {
                if (accountSession.Value.AccountUserId == accountUserId)
                {
                    _authenticatedAccountSessions.TryRemove(accountSession.Key, out AuthenticatedAccountSession _);
                }
            }
        }

        private void RemoveExpiredAccountSessions()
        {
            foreach (KeyValuePair<string, AuthenticatedAccountSession> accountSession in _authenticatedAccountSessions)
            {
                if (accountSession.Value.AccountSessionExpiresAtUtc <= DateTime.UtcNow)
                {
                    _authenticatedAccountSessions.TryRemove(accountSession.Key, out AuthenticatedAccountSession _);
                }
            }
        }
    }
}
