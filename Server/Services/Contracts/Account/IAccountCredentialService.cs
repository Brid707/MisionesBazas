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
        [OperationContract]
        AccountCredentialNotice ConfirmRegistrationEmail(AccountCredentialSubmission submission);
        [OperationContract]
        AccountCredentialNotice ConfirmRecoveryCode(AccountCredentialSubmission submission);
        [OperationContract]
        AccountCredentialNotice ResetPassword(AccountCredentialSubmission submission);
        [OperationContract]
        AccountCredentialNotice ChangeOwnPassword(AccountCredentialSubmission submission);
    }
}
