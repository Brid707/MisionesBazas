namespace Application.Models
{
    /// <summary>Identifies how storage answered when a deferred experience grant was sent again.</summary>
    public enum ExperienceReplayStatus
    {
        Saved,
        Rejected,
        StorageUnavailable
    }
}
