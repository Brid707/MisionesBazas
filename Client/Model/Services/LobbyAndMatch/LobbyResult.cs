namespace Model.Services
{
    /// <summary>Contains the server decision about a lobby request and the guest identity it may assign.</summary>
    public sealed class LobbyResult
    {
        public bool IsSuccess { get; set; }

        public LobbyFailureReason FailureReason { get; set; }

        public Lobby Lobby { get; set; }

        public int GuestUserId { get; set; }

        public string GuestSessionToken { get; set; }
    }
}
