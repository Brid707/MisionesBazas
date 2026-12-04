using Application.Models;

namespace Application.Ports
{
    /// <summary>Atomically checks the current credential and anonymizes account and social data.</summary>
    public interface IAccountDeletionRepository
    {
        AccountAnonymizationOutcome AnonymizeAccount(int accountUserId, string currentPasswordHash);
    }
}
