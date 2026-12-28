using System.Collections.Generic;

namespace ViewModel.Constants
{
    /// <summary>Centralizes the credential statuses sent by the server and their localized resource keys.</summary>
    internal static class AccountCredentialFeedback
    {
        public const string AttemptsExceededStatus = "AttemptsExceeded";
        public const string ChallengeIssuedStatus = "ChallengeIssued";
        public const string CodeConfirmedStatus = "CodeConfirmed";
        public const string CodeExpiredStatus = "CodeExpired";
        public const string CodeUnavailableStatus = "CodeUnavailable";
        public const string EmailVerifiedStatus = "EmailVerified";
        public const string PasswordUpdatedStatus = "PasswordUpdated";
        public const string PasswordUpdateUnconfirmedStatus = "PasswordUpdateUnconfirmed";
        public const string EmailVerifiedKey = "Credential_Message_EmailVerified";
        public const string PasswordInstructionsKey = "Credential_Label_PasswordInstructions";
        public const string RecoveryCodeTitleKey = "Credential_Title_RecoveryCode";
        public const string RecoveryRequestedKey = "Credential_Message_RecoveryRequested";
        public const string RegistrationInstructionsKey = "Credential_Label_RegistrationInstructions";
        public const string RegistrationPendingKey = "Credential_Message_RegistrationPending";
        public const string ResendRequestedKey = "Credential_Message_ResendRequested";
        public const string VerifyEmailTitleKey = "Credential_Title_VerifyEmail";
        private const string ErrorKeyPrefix = "Credential_Error_";
        private const string MessageKeyPrefix = "Credential_Message_";

        private static readonly HashSet<string> InformativeStatuses = new HashSet<string>
        {
            ChallengeIssuedStatus,
            CodeConfirmedStatus,
            EmailVerifiedStatus,
            PasswordUpdatedStatus
        };

        /// <summary>Composes the localized resource key that describes a credential status.</summary>
        /// <param name="status">The status reported by the server or by the transport adapter.</param>
        /// <returns>The resource key consumed by the credential views.</returns>
        public static string CreateResourceKey(string status)
        {
            string keyPrefix = InformativeStatuses.Contains(status) ? MessageKeyPrefix : ErrorKeyPrefix;
            return keyPrefix + status;
        }
    }
}
