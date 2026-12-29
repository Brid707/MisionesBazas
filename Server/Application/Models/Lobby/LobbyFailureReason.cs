namespace Application.Models
{
    /// <summary>Identifies controlled lobby operation rejections in the application layer.</summary>
    public enum LobbyFailureReason
    {
        None = 0,
        ValidationFailed = 1,
        UserNotFound = 2,
        LobbyNotFound = 3,
        LobbyFull = 4,
        LobbyInProgress = 5,
        HostRequired = 6,
        KickedParticipantReentryDenied = 7,
        PersistenceFailure = 8
    }
}
