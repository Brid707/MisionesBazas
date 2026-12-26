using System;
using System.Collections.Generic;

namespace Application.Models
{
    /// <summary>Represents one coherent public account-credential operation result.</summary>
    public sealed class AccountCredentialOutcome
    {
        public const string ChallengeIssuedStatus = "ChallengeIssued";
        public const string CodeConfirmedStatus = "CodeConfirmed";
        public const string EmailVerifiedStatus = "EmailVerified";
        public const string PasswordUpdatedStatus = "PasswordUpdated";
        public const string InvalidInputStatus = "InvalidInput";
        public const string UnavailableStatus = "Unavailable";
        public const string AccountUnavailableStatus = "AccountUnavailable";
        public const string RetryLaterStatus = "RetryLater";
        public const string InvalidCodeStatus = "InvalidCode";
        public const string CodeExpiredStatus = "CodeExpired";
        public const string AttemptsExceededStatus = "AttemptsExceeded";
        public const string CodeUnavailableStatus = "CodeUnavailable";
        public const string NotAllowedStatus = "NotAllowed";
        public const string PasswordUpdateUnconfirmedStatus = "PasswordUpdateUnconfirmed";

        private const string InvalidRejectionReasonMessage =
            "A rejected account credential outcome requires a recognized rejection status.";
        private const string InvalidCompletedStatusMessage =
            "A completed account credential outcome requires a recognized terminal completion status.";
        private const string InvalidChallengeIdentifierMessage =
            "An issued account credential challenge outcome requires a non-empty challenge identifier.";
        private const string MissingMaskedEmailMessage =
            "An issued account credential challenge outcome requires a non-empty masked email.";
        private const string MissingAuthorizationTokenMessage =
            "An authorized password-reset outcome requires a non-empty authorization token.";

        private static readonly HashSet<string> AllowedRejectionStatuses =
            new HashSet<string>(StringComparer.Ordinal)
            {
                InvalidInputStatus,
                UnavailableStatus,
                AccountUnavailableStatus,
                RetryLaterStatus,
                InvalidCodeStatus,
                CodeExpiredStatus,
                AttemptsExceededStatus,
                CodeUnavailableStatus,
                NotAllowedStatus,
                PasswordUpdateUnconfirmedStatus
            };

        private static readonly HashSet<string> AllowedCompletedStatuses =
            new HashSet<string>(StringComparer.Ordinal)
            {
                EmailVerifiedStatus,
                PasswordUpdatedStatus
            };

        private AccountCredentialOutcome(string status)
        {
            Status = status;
        }

        private AccountCredentialOutcome(string status, string passwordResetAuthorizationToken)
        {
            Status = status;
            PasswordResetAuthorizationToken = passwordResetAuthorizationToken;
        }

        private AccountCredentialOutcome(AccountEmailChallengeState challenge, string maskedEmail)
        {
            Status = ChallengeIssuedStatus;
            ChallengeId = challenge.ChallengeId;
            MaskedEmail = maskedEmail;
            NextResendAllowedAtUtc = challenge.NextResendAllowedAtUtc;
        }

        public string Status { get; }

        public Guid ChallengeId { get; }

        public string MaskedEmail { get; }

        public string PasswordResetAuthorizationToken { get; }

        public DateTime? NextResendAllowedAtUtc { get; }

        public static AccountCredentialOutcome CreateRejected(string reason)
        {
            if (string.IsNullOrWhiteSpace(reason) || !AllowedRejectionStatuses.Contains(reason))
            {
                throw new ArgumentException(InvalidRejectionReasonMessage, nameof(reason));
            }

            return new AccountCredentialOutcome(reason);
        }

        public static AccountCredentialOutcome CreateCompleted(string status)
        {
            if (string.IsNullOrWhiteSpace(status) || !AllowedCompletedStatuses.Contains(status))
            {
                throw new ArgumentException(InvalidCompletedStatusMessage, nameof(status));
            }

            return new AccountCredentialOutcome(status);
        }

        public static AccountCredentialOutcome CreateIssued(AccountEmailChallengeState challenge, string maskedEmail)
        {
            if (challenge == null)
            {
                throw new ArgumentNullException(nameof(challenge));
            }

            if (challenge.ChallengeId == Guid.Empty)
            {
                throw new ArgumentException(InvalidChallengeIdentifierMessage, nameof(challenge));
            }

            if (string.IsNullOrWhiteSpace(maskedEmail))
            {
                throw new ArgumentException(MissingMaskedEmailMessage, nameof(maskedEmail));
            }

            return new AccountCredentialOutcome(challenge, maskedEmail);
        }

        public static AccountCredentialOutcome CreateAuthorized(string token)
        {
            if (string.IsNullOrWhiteSpace(token))
            {
                throw new ArgumentException(MissingAuthorizationTokenMessage, nameof(token));
            }

            return new AccountCredentialOutcome(CodeConfirmedStatus, token);
        }
    }
}
