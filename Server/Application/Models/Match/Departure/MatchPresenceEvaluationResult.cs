namespace Application.Models
{
    /// <summary>Reports state changes and expired grace participants discovered during a match presence scan.</summary>
    public sealed class MatchPresenceEvaluationResult
    {
        public string LobbyCode { get; init; }

        public bool HasStateChanged { get; init; }

        public long CommittedMatchStateVersion { get; init; }

        public int[] ExpiredParticipantUserIds { get; init; }
    }
}
