namespace Model.Services
{
    /// <summary>Describes the wait for disconnected participants.</summary>
    public sealed class MatchReconnectionSnapshot
    {
        public bool IsWaitingForReconnection { get; set; }

        public int[] DisconnectedUserIds { get; set; }

        public int RemainingGraceSeconds { get; set; }
    }
}
