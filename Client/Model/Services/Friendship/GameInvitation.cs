namespace Model.Services
{
    /// <summary>Describes an invitation to join the lobby of a friend.</summary>
    public sealed class GameInvitation
    {
        public int SenderUserId { get; set; }

        public string SenderUsername { get; set; }

        public int ReceiverUserId { get; set; }

        public string LobbyCode { get; set; }

        public byte TargetMissionCount { get; set; }

        public int CurrentPlayerCount { get; set; }

        public byte PlayerLimit { get; set; }
    }
}
