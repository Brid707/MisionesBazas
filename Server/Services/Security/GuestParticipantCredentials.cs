using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.ServiceModel;

namespace Services.Security
{
    /// <summary>Requires a private credential to reclaim an existing guest identity on another channel.</summary>
    internal static class GuestParticipantCredentials
    {
        private const int MaximumGuestSessions = 4096;
        private const int CredentialByteLength = 32;
        private const string ParticipantNotAllowedFault = "ParticipantNotAllowed";
        private const string GuestCapacityReachedFault = "GuestCapacityReached";
        private static readonly Dictionary<int, string> CredentialsByGuestId = new Dictionary<int, string>();

        internal static void EnsureGuestAllowed(int guestUserId)
        {
            string presentedCredential = AccountSessionHeader.ReadCurrentAccountSessionToken();
            lock (CredentialsByGuestId)
            {
                if (CredentialsByGuestId.TryGetValue(guestUserId, out string expectedCredential))
                {
                    if (!string.Equals(expectedCredential, presentedCredential, StringComparison.Ordinal))
                    {
                        throw new FaultException(ParticipantNotAllowedFault);
                    }
                }
                else
                {
                    if (CredentialsByGuestId.Count >= MaximumGuestSessions)
                    {
                        throw new FaultException(GuestCapacityReachedFault);
                    }
                    CredentialsByGuestId.Add(guestUserId, CreateCredential());
                }
            }
        }

        internal static bool IsGuestCredentialValid(int guestUserId, string presentedCredential)
        {
            bool isValidCredential;
            lock (CredentialsByGuestId)
            {
                isValidCredential = guestUserId < 0 && !string.IsNullOrEmpty(presentedCredential) &&
                    CredentialsByGuestId.TryGetValue(guestUserId, out string expectedCredential) &&
                    string.Equals(expectedCredential, presentedCredential, StringComparison.Ordinal);
            }
            return isValidCredential;
        }

        internal static string GetCredential(int guestUserId)
        {
            string guestCredential;
            lock (CredentialsByGuestId)
            {
                CredentialsByGuestId.TryGetValue(guestUserId, out guestCredential);
            }
            return guestCredential;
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
