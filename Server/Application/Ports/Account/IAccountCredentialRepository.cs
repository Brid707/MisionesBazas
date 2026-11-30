using Application.Models;

namespace Application.Ports
{
    /// <summary>Persists account flags and password hashes; never persists temporary email credentials.</summary>
    public interface IAccountCredentialRepository
    {
        int RegisterPendingAccount(PendingAccountRegistration registration);
        int? FindEligibleAccountUserId(string email, bool isRegistrationVerification);
        bool MarkEmailVerified(int accountUserId);
        bool ReplacePassword(AccountPasswordReplacement replacement);
        bool IsEmailVerified(int accountUserId);
    }
}
