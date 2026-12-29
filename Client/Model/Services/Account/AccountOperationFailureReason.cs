namespace Model.Services
{
    /// <summary>Identifies controlled account registration and deactivation rejections in the client model.</summary>
    public enum AccountOperationFailureReason
    {
        None = 0,
        ValidationFailed = 1,
        EmailAlreadyRegistered = 2,
        UsernameAlreadyRegistered = 3,
        EmailPermanentlyBlocked = 4,
        PersistenceFailure = 5,
        AccountCredentialClientRequired = 6
    }
}
