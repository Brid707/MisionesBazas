using System.ServiceModel;
using Services.DataContracts;

namespace Services.Contracts
{
    /// <summary>Separates registration verification, anonymous recovery and authenticated password changes.</summary>
    [ServiceContract]
    public interface IAccountCredentialService
    {
        [OperationContract]
        AccountCredentialNotice RegisterPendingAccount(AccountCredentialSubmission submission);

        [OperationContract]
        AccountCredentialNotice RequestRegistrationVerification(AccountCredentialSubmission submission);

        [OperationContract]
        AccountCredentialNotice RequestPasswordRecovery(AccountCredentialSubmission submission);

        [OperationContract]
        AccountCredentialNotice ResendRegistrationCode(AccountCredentialSubmission submission);

        [OperationContract]
        AccountCredentialNotice ResendRecoveryCode(AccountCredentialSubmission submission);

        /// <summary>Returns a neutral challenge decision; never returns account identity or attempts left.</summary>
        [OperationContract]
        AccountCredentialNotice ConfirmRegistrationEmail(AccountCredentialSubmission submission);

        /// <summary>Returns a challenge decision or recovery authorization without infrastructure details.</summary>
        [OperationContract]
        AccountCredentialNotice ConfirmRecoveryCode(AccountCredentialSubmission submission);

        /// <summary>May return PasswordUpdateUnconfirmed; callers must not automatically resend.</summary>
        [OperationContract]
        AccountCredentialNotice ResetPassword(AccountCredentialSubmission submission);

        /// <summary>May return PasswordUpdateUnconfirmed without asserting session revocation.</summary>
        [OperationContract]
        AccountCredentialNotice ChangeOwnPassword(AccountCredentialSubmission submission);
    }
}
