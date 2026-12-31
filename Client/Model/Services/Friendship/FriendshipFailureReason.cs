namespace Model.Services
{
    /// <summary>Classifies the reasons the server gives for rejecting a social operation.</summary>
    public enum FriendshipFailureReason
    {
        None,
        ValidationFailed,
        UserNotFound,
        Duplicate,
        PlayerBlocked,
        InvalidState,
        PersistenceFailure,
        AccountSessionRequired
    }
}
