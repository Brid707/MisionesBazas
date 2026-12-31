namespace Model.Services
{
    /// <summary>Classifies the reasons for denying access to a match operation.</summary>
    public enum MatchAccessFailureReason
    {
        OperationUnavailable,
        MatchUnavailable,
        ParticipantNotAllowed,
        InvalidSubmission,
        LobbyHostRequired,
        MatchStartRejected,
        RequestLimitReached,
        MissionEvaluationUnavailable,
        MissionRetryPreparationUnavailable
    }
}
