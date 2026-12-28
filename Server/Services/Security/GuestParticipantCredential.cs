using System;

namespace Services.Security
{
    /// <summary>Holds the private credential issued to a guest and the last time it was accepted.</summary>
    internal sealed class GuestParticipantCredential
    {
        public GuestParticipantCredential(string value, DateTime lastUsedAtUtc)
        {
            Value = value;
            LastUsedAtUtc = lastUsedAtUtc;
        }

        public string Value { get; }

        public DateTime LastUsedAtUtc { get; set; }
    }
}
