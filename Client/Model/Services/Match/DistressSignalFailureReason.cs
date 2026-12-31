namespace Model.Services
{
    /// <summary>Classifies the reasons for rejecting a distress signal action.</summary>
    public enum DistressSignalFailureReason
    {
        None,
        InvalidSubmission,
        MatchUnavailable,
        ParticipantNotAllowed,
        WrongMissionAttempt,
        MissionPreparationRequired,
        MissionAttemptFinished,
        DistressAlreadyUsed,
        TrickAlreadyStarted,
        RadioAlreadyUsed,
        CardNotInHand,
        SpecialCardNotAllowed,
        InvalidStepTransition,
        OperationUnavailable
    }
}
