using System;

namespace Application.Models
{
    /// <summary>Contains AccountPasswordReplacement data without transport or persistence dependencies.</summary>
    public sealed class AccountPasswordReplacement
    {
        public int AccountUserId { get; set; }

        public string CurrentPasswordHash { get; set; }

        public string NewPasswordHash { get; set; }

        public byte[] PasswordResetAuthorizationDigest { get; set; }
    }
}
