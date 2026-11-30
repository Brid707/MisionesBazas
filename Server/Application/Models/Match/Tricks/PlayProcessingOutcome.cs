namespace Application.Models
{
    internal sealed class PlayProcessingOutcome
    {
        public CardPlayDecision Decision { get; init; }

        public MissionExperienceGrantRequest PendingExperienceGrant { get; init; }
    }
}
