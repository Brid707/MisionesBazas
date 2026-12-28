namespace Model.Session
{
    /// <summary>
    /// Represents the profile and identity data for an active user session.
    /// </summary>
    public sealed class UserSessionData
    {
        public int IdUser { get; set; }

        public string Username { get; set; }

        public string Email { get; set; }

        public string GuestSessionToken { get; set; }

        public string AccountSessionToken { get; set; }
    }
}
