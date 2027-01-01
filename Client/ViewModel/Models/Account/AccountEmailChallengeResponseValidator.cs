using System;
using System.Collections.Generic;

using Model.Services;
using TrickTakingMissions.Rules.Rules;

namespace ViewModel.Models
{
    /// <summary>Validates challenge replies and their purpose before presentation accepts server data.</summary>
    internal static class AccountEmailChallengeResponseValidator
    {
        private const string MaskedEmailMarker = "***";
        private static readonly HashSet<AccountCredentialClientStatus> RejectionStatuses =
            new HashSet<AccountCredentialClientStatus>
            {
                AccountCredentialClientStatus.Unavailable,
                AccountCredentialClientStatus.InvalidInput,
                AccountCredentialClientStatus.AccountUnavailable,
                AccountCredentialClientStatus.RetryLater,
                AccountCredentialClientStatus.InvalidCode,
                AccountCredentialClientStatus.CodeExpired,
                AccountCredentialClientStatus.AttemptsExceeded,
                AccountCredentialClientStatus.CodeUnavailable,
                AccountCredentialClientStatus.NotAllowed,
                AccountCredentialClientStatus.ConnectionFailed,
                AccountCredentialClientStatus.ConnectionTimeout,
                AccountCredentialClientStatus.ClientConfigurationInvalid
            };

        public static bool HasValidIssuedChallenge(AccountCredentialResult notice)
        {
            return notice != null && notice.Status == AccountCredentialClientStatus.ChallengeIssued &&
                notice.ChallengeId != Guid.Empty && !string.IsNullOrWhiteSpace(notice.MaskedEmail) &&
                notice.MaskedEmail.Length <= AccountCredentialRules.MaximumEmailLength + MaskedEmailMarker.Length &&
                notice.MaskedEmail.Contains(MaskedEmailMarker) && notice.NextResendAllowedAtUtc.HasValue &&
                notice.NextResendAllowedAtUtc.Value > DateTime.MinValue;
        }

        public static bool IsExpectedRejection(AccountCredentialClientStatus status)
        {
            return RejectionStatuses.Contains(status);
        }

        public static bool HasExpectedConfirmation(AccountCredentialResult notice, bool isRegistrationVerification)
        {
            bool isExpected;
            switch (notice.Status)
            {
                case AccountCredentialClientStatus.EmailVerified:
                case AccountCredentialClientStatus.EmailVerificationUnconfirmed:
                    isExpected = isRegistrationVerification;
                    break;
                case AccountCredentialClientStatus.CodeConfirmed:
                    isExpected = !isRegistrationVerification &&
                        !string.IsNullOrWhiteSpace(notice.PasswordResetAuthorizationToken) &&
                        notice.PasswordResetAuthorizationToken.Length <=
                            AccountCredentialRules.MaximumResetAuthorizationTokenLength;
                    break;
                default:
                    isExpected = IsExpectedRejection(notice.Status);
                    break;
            }
            return isExpected;
        }
    }
}
