using System;
using System.Collections.Generic;
using System.Linq;
using System.ServiceModel;
using Application.Ports;
using Services.DataContracts;

namespace Services.Security
{
    /// <summary>Keeps the guest identities in server memory; a server restart discards all of them.</summary>
    public sealed class GuestParticipantCredentialRegistry : IGuestParticipantCredentialRegistry
    {
        /// <summary>
        /// Bounds the guest identities remembered by the whole server process, not by room. Each entry keeps one
        /// 44-character credential, so the limit holds the registry under roughly 1 MB; it is a memory safeguard and
        /// not a measured player capacity. When it is reached, idle entries are released first and, if none has
        /// expired, new guests are rejected without affecting the registered ones.
        /// </summary>
        private const int MaximumGuestSessions = 4096;

        /// <summary>
        /// Matches the lifetime of account sessions, but counts from the last accepted use so that a guest who is
        /// still playing never loses the identity.
        /// </summary>
        private const int GuestSessionIdleLifetimeHours = 12;

        /// <summary>
        /// Bounds each token received from a client before it is searched, for every guest operation of the server
        /// process. It is the same limit that the profile service applies to the token it receives and leaves room
        /// above the 44 characters of an issued token. A longer token is treated as unknown: it identifies no guest,
        /// and a guest session start or room entry that presents it receives a new identity.
        /// </summary>
        private const int MaximumGuestTokenLength = 256;

        private readonly Dictionary<string, GuestParticipantCredential> _credentialsByToken =
            new Dictionary<string, GuestParticipantCredential>(StringComparer.Ordinal);
        private readonly ISystemClock _systemClock;
        private int _lastIssuedGuestUserId = GuestParticipantCredential.UnresolvedGuestUserId;

        public GuestParticipantCredentialRegistry(ISystemClock systemClock)
        {
            _systemClock = systemClock;
        }

        public GuestParticipantCredential ResolveOrIssueCredential(string presentedToken)
        {
            DateTime currentTimeUtc = _systemClock.UtcNow;
            GuestParticipantCredential credential;
            lock (_credentialsByToken)
            {
                credential = RenewActiveCredential(presentedToken, currentTimeUtc) ?? IssueCredential(currentTimeUtc);
            }

            return credential;
        }

        public int ResolveGuestUserId(string presentedToken)
        {
            GuestParticipantCredential credential;
            lock (_credentialsByToken)
            {
                credential = RenewActiveCredential(presentedToken, _systemClock.UtcNow);
            }

            return credential?.GuestUserId ?? GuestParticipantCredential.UnresolvedGuestUserId;
        }

        private GuestParticipantCredential RenewActiveCredential(string presentedToken, DateTime currentTimeUtc)
        {
            GuestParticipantCredential activeCredential = null;
            if (!string.IsNullOrEmpty(presentedToken) && presentedToken.Length <= MaximumGuestTokenLength &&
                _credentialsByToken.TryGetValue(presentedToken, out GuestParticipantCredential credential) &&
                !HasExpired(credential, currentTimeUtc))
            {
                credential.RecordUse(currentTimeUtc);
                activeCredential = credential;
            }

            return activeCredential;
        }

        private GuestParticipantCredential IssueCredential(DateTime currentTimeUtc)
        {
            RemoveExpiredCredentials(currentTimeUtc);
            if (_credentialsByToken.Count >= MaximumGuestSessions)
            {
                var capacityFault = new GuestSessionFault
                {
                    FailureReason = GuestSessionFailureReason.GuestCapacityReached
                };
                throw new FaultException<GuestSessionFault>(capacityFault,
                    nameof(GuestSessionFailureReason.GuestCapacityReached));
            }

            _lastIssuedGuestUserId--;
            var credential = new GuestParticipantCredential(_lastIssuedGuestUserId,
                SessionTokenGenerator.CreateToken(), currentTimeUtc);
            _credentialsByToken.Add(credential.Value, credential);

            return credential;
        }

        private void RemoveExpiredCredentials(DateTime currentTimeUtc)
        {
            string[] expiredTokens = _credentialsByToken.Where(entry => HasExpired(entry.Value, currentTimeUtc))
                .Select(entry => entry.Key).ToArray();
            foreach (string expiredToken in expiredTokens)
            {
                _credentialsByToken.Remove(expiredToken);
            }
        }

        private static bool HasExpired(GuestParticipantCredential credential, DateTime currentTimeUtc)
        {
            return currentTimeUtc - credential.LastUsedAtUtc >= TimeSpan.FromHours(GuestSessionIdleLifetimeHours);
        }
    }
}
