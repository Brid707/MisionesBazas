using System;

namespace Application.Models
{
    /// <summary>Contains AccountCredentialRequest data without transport or persistence dependencies.</summary>
    public sealed class AccountCredentialRequest
    {
        public string Email { get; set; }

        public string Username { get; set; }

        public string CurrentPassword { get; set; }

        public string NewPassword { get; set; }

        public string EmailCultureName { get; set; }

        public Guid ChallengeId { get; set; }

        public string VerificationCode { get; set; }

        public string PasswordResetAuthorizationToken { get; set; }

        public string AccountSessionToken { get; set; }
    }
}
