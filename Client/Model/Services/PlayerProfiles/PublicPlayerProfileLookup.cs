namespace Model.Services
{
    /// <summary>Identifies a public profile and the viewer who is requesting it.</summary>
    public sealed class PublicPlayerProfileLookup
    {
        public int ProfileOwnerUserId { get; set; }

        public string ProfileOwnerUsername { get; set; }

        public string AccountSessionToken { get; set; }

        public int GuestViewerUserId { get; set; }

        public string GuestSessionToken { get; set; }

        public string LobbyCode { get; set; }
    }
}
