namespace Model.Services
{
    /// <summary>Identifies a local adapter operation, never an authority supplied to the server.</summary>
    public enum AccountCredentialOperation
    {
        RegisterPendingAccount,
        RequestRegistrationVerification,
        RequestPasswordRecovery,
        ResendRegistrationCode,
        ResendRecoveryCode,
        ConfirmRegistrationEmail,
        ConfirmRecoveryCode,
        ResetPassword,
        ChangeOwnPassword
    }
}
