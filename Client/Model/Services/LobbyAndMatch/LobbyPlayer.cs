namespace Model.Services
{
    /// <summary>Describes a participant of a lobby room.</summary>
    public sealed class LobbyPlayer
    {
        public int IdUser { get; set; }

        public string Username { get; set; }

        public bool IsHost { get; set; }

        public bool IsReady { get; set; }
    }
}
