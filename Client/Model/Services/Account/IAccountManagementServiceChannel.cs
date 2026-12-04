using System.ServiceModel;
using System.Threading.Tasks;

namespace Model.Services
{
    [ServiceContract(Name = "IAccountManagementService")]
    internal interface IAccountManagementServiceChannel : IClientChannel
    {
        [OperationContract(Name = "DeleteOwnAccount")]
        Task<AccountDeletionStatusContract> DeleteOwnAccountAsync(AccountDeletionRequestContract request);

        [OperationContract(Name = "RegisterUser")]
        OperationResultContract RegisterUser(UserRegisterContract user);

        [OperationContract(Name = "RegisterUser")]
        Task<OperationResultContract> RegisterUserAsync(UserRegisterContract user);
    }
}
