using System;

namespace Application.Models
{
    /// <summary>Represents one coherent public account-credential operation result.</summary>
    public sealed class AccountCredentialOutcome
    {
        private AccountCredentialOutcome(string status)
        {
            Status = status;
        }

        public string Status { get; }
        public Guid ChallengeId { get; private set; }
        public string MaskedEmail { get; private set; }
        public string PasswordResetAuthorizationToken { get; private set; }
        public DateTime? NextResendAllowedAtUtc { get; private set; }

        public static AccountCredentialOutcome Rejected(string reason)
        {
            return new AccountCredentialOutcome(reason);
        }

        public static AccountCredentialOutcome Completed(string status)
        {
            return new AccountCredentialOutcome(status);
        }

        public static AccountCredentialOutcome Issued(AccountEmailChallengeState challenge, string maskedEmail)
        {
            return new AccountCredentialOutcome("ChallengeIssued")
            {
                ChallengeId = challenge.ChallengeId,
                MaskedEmail = maskedEmail,
                NextResendAllowedAtUtc = challenge.NextResendAllowedAtUtc
            };
        }

        public static AccountCredentialOutcome Authorized(string token)
        {
            return new AccountCredentialOutcome("CodeConfirmed")
            {
                PasswordResetAuthorizationToken = token
            };
        }
    }
}
