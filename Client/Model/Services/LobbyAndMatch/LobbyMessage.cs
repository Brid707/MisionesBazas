namespace Model.Services
{
    /// <summary>Contains a chat message published in a lobby room.</summary>
    public sealed class LobbyMessage
    {
        public int SenderUserId { get; set; }

        public string SenderUsername { get; set; }

        public string Message { get; set; }
    }
}
