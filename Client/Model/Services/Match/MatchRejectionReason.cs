namespace Model.Services
{
    /// <summary>Classifies the reasons for rejecting a card play.</summary>
    public enum MatchRejectionReason
    {
        None,
        MatchUnavailable,
        ParticipantNotAllowed,
        InvalidSubmission,
        SubmissionIdentityReused,
        StaleMatchState,
        NotPlayerTurn,
        CardNotInHand,
        MustFollowLeadSuit,
        DealCompleted,
        SubmissionCapacityReached,
        MissionPreparationRequired,
        MissionAttemptFinished,
        WrongMissionAttempt
    }
}
