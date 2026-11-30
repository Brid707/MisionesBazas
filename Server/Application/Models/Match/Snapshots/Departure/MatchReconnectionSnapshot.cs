namespace Application.Models
{
    /// <summary>Exposes public reconnection grace state while a match pauses for missing players.</summary>
    public sealed class MatchReconnectionSnapshot
    {
        public bool IsWaitingForReconnection { get; set; }

        public int[] DisconnectedUserIds { get; set; }

        public int RemainingGraceSeconds { get; set; }
    }
}
