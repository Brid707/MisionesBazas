using System.ServiceModel;
using System.Threading.Tasks;

namespace Model.Services
{
    /// <summary>Defines the account registration and deletion operations published by the server.</summary>
    [ServiceContract]
    internal interface IAccountManagementService
    {
        [OperationContract(Name = "DeleteOwnAccount")]
        Task<AccountDeletionStatusContract> DeleteOwnAccountAsync(AccountDeletionRequestContract request);

        [OperationContract(Name = "RegisterUser")]
        OperationResultContract RegisterUser(UserRegisterContract user);

        [OperationContract(Name = "RegisterUser")]
        Task<OperationResultContract> RegisterUserAsync(UserRegisterContract user);
    }
}
