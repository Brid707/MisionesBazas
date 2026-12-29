using System;
using System.Collections.Generic;

namespace Application.Models
{
    /// <summary>Represents one coherent public account-credential operation result.</summary>
    public sealed class AccountCredentialOutcome
    {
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

        private static readonly HashSet<AccountCredentialStatus> AllowedRejectionStatuses =
            new HashSet<AccountCredentialStatus>
            {
                AccountCredentialStatus.InvalidInput,
                AccountCredentialStatus.Unavailable,
                AccountCredentialStatus.AccountUnavailable,
                AccountCredentialStatus.RetryLater,
                AccountCredentialStatus.InvalidCode,
                AccountCredentialStatus.CodeExpired,
                AccountCredentialStatus.AttemptsExceeded,
                AccountCredentialStatus.CodeUnavailable,
                AccountCredentialStatus.NotAllowed,
                AccountCredentialStatus.PasswordUpdateUnconfirmed
            };

        private static readonly HashSet<AccountCredentialStatus> AllowedCompletedStatuses =
            new HashSet<AccountCredentialStatus>
            {
                AccountCredentialStatus.EmailVerified,
                AccountCredentialStatus.PasswordUpdated
            };

        private AccountCredentialOutcome(AccountCredentialStatus status)
        {
            Status = status;
        }

        private AccountCredentialOutcome(AccountCredentialStatus status, string passwordResetAuthorizationToken)
        {
            Status = status;
            PasswordResetAuthorizationToken = passwordResetAuthorizationToken;
        }

        private AccountCredentialOutcome(AccountEmailChallengeState challenge, string maskedEmail)
        {
            Status = AccountCredentialStatus.ChallengeIssued;
            ChallengeId = challenge.ChallengeId;
            MaskedEmail = maskedEmail;
            NextResendAllowedAtUtc = challenge.NextResendAllowedAtUtc;
        }

        public AccountCredentialStatus Status { get; }

        public Guid ChallengeId { get; }

        public string MaskedEmail { get; }

        public string PasswordResetAuthorizationToken { get; }

        public DateTime? NextResendAllowedAtUtc { get; }

        public static AccountCredentialOutcome CreateRejected(AccountCredentialStatus reason)
        {
            if (!AllowedRejectionStatuses.Contains(reason))
            {
                throw new ArgumentException(InvalidRejectionReasonMessage, nameof(reason));
            }

            return new AccountCredentialOutcome(reason);
        }

        public static AccountCredentialOutcome CreateCompleted(AccountCredentialStatus status)
        {
            if (!AllowedCompletedStatuses.Contains(status))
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

            return new AccountCredentialOutcome(AccountCredentialStatus.CodeConfirmed, token);
        }
    }
}
