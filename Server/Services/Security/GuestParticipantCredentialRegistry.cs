using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.ServiceModel;

namespace Services.Security
{
    /// <summary>Requires a private credential to reclaim an existing guest identity on another channel.</summary>
    internal static class GuestParticipantCredentialRegistry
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
        private const int CredentialByteLength = 32;
        private const string ParticipantNotAllowedFault = "ParticipantNotAllowed";
        private const string GuestCapacityReachedFault = "GuestCapacityReached";

        private static readonly Dictionary<int, GuestParticipantCredential> CredentialsByGuestId =
            new Dictionary<int, GuestParticipantCredential>();

        internal static void EnsureGuestAllowed(int guestUserId)
        {
            string presentedCredential = AccountSessionHeader.ReadCurrentAccountSessionToken();
            DateTime currentTimeUtc = DateTime.UtcNow;
            lock (CredentialsByGuestId)
            {
                bool isRegistered = CredentialsByGuestId.TryGetValue(guestUserId,
                    out GuestParticipantCredential credential);
                if (isRegistered && IsMatchingCredential(credential, presentedCredential))
                {
                    credential.LastUsedAtUtc = currentTimeUtc;
                }
                else if (isRegistered && !HasExpired(credential, currentTimeUtc))
                {
                    throw new FaultException(ParticipantNotAllowedFault);
                }
                else
                {
                    IssueCredential(guestUserId, currentTimeUtc);
                }
            }
        }

        internal static bool IsGuestCredentialValid(int guestUserId, string presentedCredential)
        {
            bool isValidCredential;
            lock (CredentialsByGuestId)
            {
                isValidCredential = guestUserId < 0 && !string.IsNullOrEmpty(presentedCredential) &&
                    CredentialsByGuestId.TryGetValue(guestUserId, out GuestParticipantCredential credential) &&
                    !HasExpired(credential, DateTime.UtcNow) && IsMatchingCredential(credential, presentedCredential);
            }

            return isValidCredential;
        }

        internal static string GetCredential(int guestUserId)
        {
            string guestCredential;
            lock (CredentialsByGuestId)
            {
                CredentialsByGuestId.TryGetValue(guestUserId, out GuestParticipantCredential credential);
                guestCredential = credential?.Value;
            }

            return guestCredential;
        }

        private static void IssueCredential(int guestUserId, DateTime currentTimeUtc)
        {
            RemoveExpiredCredentials(currentTimeUtc);
            if (CredentialsByGuestId.Count >= MaximumGuestSessions)
            {
                throw new FaultException(GuestCapacityReachedFault);
            }

            CredentialsByGuestId.Add(guestUserId, new GuestParticipantCredential(CreateCredential(), currentTimeUtc));
        }

        private static void RemoveExpiredCredentials(DateTime currentTimeUtc)
        {
            int[] expiredGuestIds = CredentialsByGuestId.Where(entry => HasExpired(entry.Value, currentTimeUtc))
                .Select(entry => entry.Key).ToArray();
            foreach (int expiredGuestId in expiredGuestIds)
            {
                CredentialsByGuestId.Remove(expiredGuestId);
            }
        }

        private static bool HasExpired(GuestParticipantCredential credential, DateTime currentTimeUtc)
        {
            return currentTimeUtc - credential.LastUsedAtUtc >= TimeSpan.FromHours(GuestSessionIdleLifetimeHours);
        }

        private static bool IsMatchingCredential(GuestParticipantCredential credential, string presentedCredential)
        {
            return string.Equals(credential.Value, presentedCredential, StringComparison.Ordinal);
        }

        private static string CreateCredential()
        {
            var credentialBytes = new byte[CredentialByteLength];
            using (RandomNumberGenerator randomGenerator = RandomNumberGenerator.Create())
            {
                randomGenerator.GetBytes(credentialBytes);
            }

            return Convert.ToBase64String(credentialBytes);
        }
    }
}
