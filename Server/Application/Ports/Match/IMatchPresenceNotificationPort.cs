namespace Application.Ports
{
    /// <summary>Notifies connected rooms of presence state transitions and grace-period expirations.</summary>
    public interface IMatchPresenceNotificationPort : IMatchStateChangePublisher
    {
        void ExpireDisconnectedMatchParticipant(string lobbyCode, int participantUserId);
    }
}
