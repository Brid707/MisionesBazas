using System;

namespace Model.Services
{
    /// <summary>Carries the input of one account-credential request.</summary>
    public sealed class AccountCredentialSubmission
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
