using System;

namespace Application.Models
{
    /// <summary>Contains AccountEmailChallengeIssue data without transport or persistence dependencies.</summary>
    public sealed class AccountEmailChallengeIssue
    {
        public Guid ChallengeId { get; set; }

        public string Email { get; set; }

        public byte[] RecipientEmailDigest { get; set; }

        public byte[] RequesterDigest { get; set; }

        public byte[] VerificationCodeDigest { get; set; }

        public byte Purpose { get; set; }

        public DateTime RequestedAtUtc { get; set; }
    }
}
