namespace Model.Services
{
    /// <summary>Classifies the reasons that prevent a radio communication.</summary>
    public enum RadioCommunicationFailureReason
    {
        None,
        InvalidSubmission,
        MatchUnavailable,
        ParticipantNotAllowed,
        WrongMissionAttempt,
        SubmissionIdentityReused,
        StaleMatchState,
        MissionPreparationRequired,
        MissionAttemptFinished,
        CardNotInHand,
        SpecialCardNotAllowed,
        AlreadyCommunicatedThisAttempt,
        CannotCommunicateDuringActiveTrick,
        InvalidTokenPositionForCard,
        RequestLimitReached,
        OperationUnavailable,
        DisruptedUntilTrick,
        SilencedByCaptain
    }
}
