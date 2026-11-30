using System.Threading.Tasks;
using Model.AccountCredentialService;

namespace Model.Services
{
    /// <summary>Defines asynchronous account-credential requests independently of WPF presentation.</summary>
    public interface IAccountCredentialClient
    {
        Task<AccountCredentialNotice> ExecuteAsync(AccountCredentialOperation operation,
            AccountCredentialSubmission submission);
    }
}
