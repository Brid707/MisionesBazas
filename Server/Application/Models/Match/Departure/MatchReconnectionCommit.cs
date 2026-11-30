namespace Application.Models
{
    /// <summary>Reports the outcome of marking a reconnected participant back into an active match.</summary>
    public sealed class MatchReconnectionCommit
    {
        public bool HasStateChanged { get; init; }

        public long CommittedMatchStateVersion { get; init; }
    }
}
