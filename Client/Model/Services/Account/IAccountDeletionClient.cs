using System.Threading.Tasks;

namespace Model.Services
{
    /// <summary>Submits one authenticated account deletion without automatic retransmission.</summary>
    public interface IAccountDeletionClient
    {
        Task<AccountDeletionStatus> DeleteOwnAccountAsync(string accountSessionToken, string currentPassword);
    }
}
