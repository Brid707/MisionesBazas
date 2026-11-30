namespace Application.Models
{
    /// <summary>
    /// Represents password-matched account data; email verification is still required before issuing a session.
    /// </summary>
    public sealed class AuthenticatedUserData
    {
        public bool IsEmailVerified { get; set; }

        public int IdUser { get; set; }

        public string Username { get; set; }

        public string Email { get; set; }
    }
}
