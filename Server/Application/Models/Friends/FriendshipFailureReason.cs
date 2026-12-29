namespace Application.Models.Friendship
{
    /// <summary>Identifies controlled friendship and friend-request rejections in the application layer.</summary>
    public enum FriendshipFailureReason
    {
        None = 0,
        ValidationFailed = 1,
        UserNotFound = 2,
        Duplicate = 3,
        PlayerBlocked = 4,
        InvalidState = 5,
        PersistenceFailure = 6
    }
}
