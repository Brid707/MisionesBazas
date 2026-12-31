namespace Model.Services
{
    /// <summary>Classifies the reasons for rejecting an objective draft action.</summary>
    public enum MissionObjectiveDraftRejectionReason
    {
        None,
        MatchUnavailable,
        ParticipantNotAllowed,
        InvalidSubmission,
        SubmissionIdentityReused,
        StaleMatchState,
        NotDraftTurn,
        ObjectiveUnavailable,
        PreparationCompleted,
        RequestLimitReached,
        UnsupportedDraftMode,
        SubmissionExpired
    }
}
