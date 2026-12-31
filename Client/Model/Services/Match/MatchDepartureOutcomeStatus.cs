namespace Model.Services
{
    /// <summary>Classifies how the departure of a participant was resolved.</summary>
    public enum MatchDepartureOutcomeStatus
    {
        None,
        VotingResolution,
        ReturnedToLobby,
        RestartedWithThreePlayers,
        TerminatedMatchExit
    }
}
