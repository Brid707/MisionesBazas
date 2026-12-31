namespace Model.Services
{
    /// <summary>Describes the server-confirmed state of a lobby room.</summary>
    public sealed class Lobby
    {
        public string LobbyCode { get; set; }

        public int HostUserId { get; set; }

        public bool IsPrivate { get; set; }

        public bool IsChatSendingAvailable { get; set; }

        public byte PlayerLimit { get; set; }

        public byte TargetMissionCount { get; set; }

        public byte Status { get; set; }

        public long StateVersion { get; set; }

        public LobbyPlayer[] Players { get; set; }
    }
}
