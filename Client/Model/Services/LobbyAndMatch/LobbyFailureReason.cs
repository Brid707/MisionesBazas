namespace Model.Services
{
    /// <summary>Classifies the reasons the server gives for rejecting a lobby request.</summary>
    public enum LobbyFailureReason
    {
        None,
        ValidationFailed,
        UserNotFound,
        LobbyNotFound,
        LobbyFull,
        LobbyInProgress,
        HostRequired,
        KickedParticipantReentryDenied,
        PersistenceFailure
    }
}
