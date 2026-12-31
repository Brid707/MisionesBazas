namespace Model.Services
{
    /// <summary>Classifies the progress towards the next mission attempt.</summary>
    public enum MissionTransitionStatus
    {
        Inactive,
        WaitingForParticipants,
        CountingDown,
        Preparing,
        PreparationFailed,
        AttemptLimitReached,
        CampaignCompleted,
        MissionUnavailable
    }
}
