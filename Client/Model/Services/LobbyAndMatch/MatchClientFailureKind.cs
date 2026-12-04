namespace Model.Services
{
    public enum MatchClientFailureKind
    {
        CommunicationLost,
        Timeout,
        MatchUnavailable,
        AccessDenied,
        RadioCommunicationRejected,
        MissionPreparationRejected,
        DistressSignalRejected,
        DepartureResolutionRejected
    }
}
