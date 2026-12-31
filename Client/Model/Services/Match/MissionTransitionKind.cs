namespace Model.Services
{
    /// <summary>Classifies the mission that follows a finished attempt.</summary>
    public enum MissionTransitionKind
    {
        None,
        RetryCurrentMission,
        AdvanceToNextMission
    }
}
