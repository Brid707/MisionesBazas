using System.Collections.Generic;
using Model.Services;

namespace ViewModel.Constants
{
    /// <summary>Centralizes the credential statuses and their localized resource keys.</summary>
    internal static class AccountCredentialFeedback
    {
        public const string EmailVerifiedKey = "Credential_Message_EmailVerified";
        public const string PasswordInstructionsKey = "Credential_Label_PasswordInstructions";
        public const string RecoveryCodeTitleKey = "Credential_Title_RecoveryCode";
        public const string RecoveryRequestedKey = "Credential_Message_RecoveryRequested";
        public const string RegistrationInstructionsKey = "Credential_Label_RegistrationInstructions";
        public const string RegistrationPendingKey = "Credential_Message_RegistrationPending";
        public const string ResendRequestedKey = "Credential_Message_ResendRequested";
        public const string VerifyEmailTitleKey = "Credential_Title_VerifyEmail";
        public const string RegistrationUnconfirmedKey = "Credential_Error_RegistrationUnconfirmed";
        public const string RegistrationVerificationUnavailableKey =
            "Credential_Error_RegistrationVerificationUnavailable";
        public const string RecoveryViewUnavailableKey = "Credential_Error_RecoveryViewUnavailable";
        public const string RecoveryResetViewUnavailableKey = "Credential_Error_RecoveryResetViewUnavailable";
        public const string ChangePasswordNotAllowedKey = "Credential_Error_ChangePasswordNotAllowed";
        private const string ErrorKeyPrefix = "Credential_Error_";
        private const string MessageKeyPrefix = "Credential_Message_";

        private static readonly HashSet<AccountCredentialClientStatus> InformativeStatuses =
            new HashSet<AccountCredentialClientStatus>
            {
                AccountCredentialClientStatus.ChallengeIssued,
                AccountCredentialClientStatus.CodeConfirmed,
                AccountCredentialClientStatus.EmailVerified,
                AccountCredentialClientStatus.PasswordUpdated
            };

        /// <summary>Composes the localized resource key that describes a credential status.</summary>
        /// <param name="status">The status reported by the server or by the transport adapter.</param>
        /// <returns>The resource key consumed by the credential views.</returns>
        public static string CreateResourceKey(AccountCredentialClientStatus status)
        {
            string keyPrefix = InformativeStatuses.Contains(status) ? MessageKeyPrefix : ErrorKeyPrefix;
            return keyPrefix + status;
        }
    }
}
