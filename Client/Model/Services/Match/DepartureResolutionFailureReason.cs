namespace Model.Services
{
    /// <summary>Classifies the reasons for rejecting a departure resolution vote.</summary>
    public enum DepartureResolutionFailureReason
    {
        None,
        InvalidSubmission,
        MatchUnavailable,
        ParticipantNotAllowed,
        WrongMissionAttempt,
        VotingNotActive,
        AlreadyVoted,
        StaleMatchState,
        OperationUnavailable
    }
}
