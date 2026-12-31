namespace Model.Services
{
    /// <summary>Classifies the reasons for rejecting a mission preparation request.</summary>
    public enum MissionPreparationFailureReason
    {
        None,
        InvalidSubmission,
        MatchUnavailable,
        ParticipantNotAllowed,
        WrongMissionAttempt,
        SubmissionIdentityReused,
        StageMismatch,
        StaleMatchState,
        CaptainRequired,
        InvalidTarget,
        ResponsesPending,
        AlreadyAnswered,
        RequestLimitReached,
        OperationUnavailable
    }
}
