using System;

namespace Application.Models
{
    /// <summary>
    /// Contains AccountEmailChallengeConfirmation data without transport or persistence dependencies.
    /// </summary>
    public sealed class AccountEmailChallengeConfirmation
    {
        public Guid ChallengeId { get; set; }

        public byte Purpose { get; set; }

        public byte[] VerificationCodeDigest { get; set; }

        public byte[] ResetAuthorizationDigest { get; set; }

        public DateTime EvaluatedAtUtc { get; set; }
    }
}
