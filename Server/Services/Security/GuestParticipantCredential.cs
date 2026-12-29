using System;

namespace Services.Security
{
    /// <summary>Associates a server-issued token with its guest identity and the last time it was accepted.</summary>
    public sealed class GuestParticipantCredential
    {
        /// <summary>Identifier returned when no active token identifies a guest.</summary>
        public const int UnresolvedGuestUserId = 0;

        public GuestParticipantCredential(int guestUserId, string value, DateTime lastUsedAtUtc)
        {
            GuestUserId = guestUserId;
            Value = value;
            LastUsedAtUtc = lastUsedAtUtc;
        }

        public int GuestUserId { get; }

        public string Value { get; }

        public DateTime LastUsedAtUtc { get; private set; }

        public void RecordUse(DateTime usedAtUtc)
        {
            LastUsedAtUtc = usedAtUtc;
        }
    }
}
