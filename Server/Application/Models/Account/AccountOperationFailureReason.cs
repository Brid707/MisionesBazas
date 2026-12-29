namespace Application.Models
{
    /// <summary>
    /// Identifies controlled account registration and deactivation rejections in the application layer.
    /// </summary>
    public enum AccountOperationFailureReason
    {
        None = 0,
        ValidationFailed = 1,
        EmailAlreadyRegistered = 2,
        UsernameAlreadyRegistered = 3,
        EmailPermanentlyBlocked = 4,
        PersistenceFailure = 5
    }
}
