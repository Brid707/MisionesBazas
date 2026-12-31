using System;
using System.Threading.Tasks;

namespace Model.Services
{
    /// <summary>Submits one authenticated account deletion without automatic retransmission.</summary>
    public interface IAccountDeletionClient : IDisposable
    {
        Task<AccountDeletionStatus> DeleteOwnAccountAsync(string accountSessionToken, string currentPassword);
    }
}
