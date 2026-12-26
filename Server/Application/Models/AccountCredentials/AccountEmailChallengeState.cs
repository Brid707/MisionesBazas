using System;

namespace Application.Models
{
    /// <summary>Contains AccountEmailChallengeState data without transport or persistence dependencies.</summary>
    public sealed class AccountEmailChallengeState
    {
        public Guid ChallengeId { get; set; }

        public int? AccountUserId { get; set; }

        public byte Purpose { get; set; }

        public byte[] RecipientEmailDigest { get; set; }

        public byte[] VerificationCodeDigest { get; set; }

        public byte[] RequesterDigest { get; set; }

        public DateTime CreatedAtUtc { get; set; }

        public DateTime ExpiresAtUtc { get; set; }

        public DateTime NextResendAllowedAtUtc { get; set; }

        public int RemainingVerificationAttempts { get; set; }

        public bool IsConsumed { get; set; }
    }
}
