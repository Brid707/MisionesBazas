namespace Application.Models
{
    /// <summary>Represents the authoritative result of a participant exiting an active match.</summary>
    public sealed record MatchDepartureOutcome
    {
        public bool IsProcessed { get; init; }

        public MatchDepartureResolutionStatus ResolutionStatus { get; init; }

        public int DepartedUserId { get; init; }

        public long CommittedMatchStateVersion { get; init; }

        public bool ShouldRemoveMatch { get; init; }
    }
}
