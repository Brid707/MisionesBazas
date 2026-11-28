namespace Application.Models
{
    /// <summary>Describes the outcome of a participant leaving an active match.</summary>
    public enum MatchDepartureResolutionStatus
    {
        None = 0,
        VotingResolution = 1,
        ReturnedToLobby = 2,
        RestartedWithThreePlayers = 3,
        TerminatedMatchExit = 4
    }
}
