using System;

namespace Model.Services
{
    /// <summary>Encapsulates a normalized client account-credential result independent of WCF proxy types.</summary>
    public sealed class AccountCredentialResult
    {
        public AccountCredentialClientStatus Status { get; set; }

        public Guid ChallengeId { get; set; }

        public string MaskedEmail { get; set; }

        public string PasswordResetAuthorizationToken { get; set; }

        public DateTime? NextResendAllowedAtUtc { get; set; }
    }
}
