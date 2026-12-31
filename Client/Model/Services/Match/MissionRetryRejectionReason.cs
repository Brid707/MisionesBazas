namespace Model.Services
{
    /// <summary>Classifies the reasons for rejecting a mission retry.</summary>
    public enum MissionRetryRejectionReason
    {
        None,
        MatchUnavailable,
        ParticipantNotAllowed,
        InvalidSubmission,
        SubmissionIdentityReused,
        WrongMissionAttempt,
        RetryUnavailable,
        StaleMatchState,
        SubmissionExpired,
        RequestLimitReached,
        AttemptLimitReached
    }
}
