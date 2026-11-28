namespace Application.Models
{
    /// <summary>Represents the committed outcome of a post-departure resolution vote.</summary>
    public sealed record DepartureResolutionCommit
    {
        public DepartureResolutionRejection Rejection { get; init; }

        public bool HasStateChanged { get; init; }

        public MatchDepartureResolutionStatus ResolutionStatus { get; init; }

        public long CommittedMatchStateVersion { get; init; }
    }
}
