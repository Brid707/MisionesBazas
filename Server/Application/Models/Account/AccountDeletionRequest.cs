namespace Application.Models
{
    /// <summary>Carries proof of the current session; never accepts a target account identifier.</summary>
    public sealed class AccountDeletionRequest
    {
        public string AccountSessionToken { get; set; }

        public string CurrentPasswordHash { get; set; }
    }
}
