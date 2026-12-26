namespace Application.Models
{
    /// <summary>Retains the request fingerprint and detached decision for safe replays.</summary>
    public sealed record ProcessedCardPlay
    {
        public int ParticipantUserId { get; init; }

        public int MissionAttemptId { get; init; }

        public int CardId { get; init; }

        public long ExpectedMatchStateVersion { get; init; }

        public CardPlayDecision Decision { get; init; }
    }
}
