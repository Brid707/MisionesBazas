using Application.Models;

namespace Application.Ports
{
    /// <summary>Requests deletion of the account identified by its authenticated session.</summary>
    public interface IAccountDeletionUseCase
    {
        AccountDeletionStatus DeleteOwnAccount(AccountDeletionRequest request);
    }
}
