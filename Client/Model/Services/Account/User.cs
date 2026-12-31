namespace Model.Services
{
    /// <summary>Contains the identity that the server issues to an account or a guest.</summary>
    public sealed class User
    {
        public int IdUser { get; set; }

        public string Username { get; set; }

        public string Email { get; set; }

        public string AccountSessionToken { get; set; }

        public ChatAccountBanNotice ChatAccountBanNotice { get; set; }
    }
}
