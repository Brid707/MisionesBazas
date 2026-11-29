using System.ServiceModel;
using System.Threading.Tasks;

namespace Model.Services
{
    [ServiceContract(Name = "IAccountManagementService", Namespace = "http://tempuri.org/")]
    internal interface IAccountManagementServiceChannel : IClientChannel
    {
        [OperationContract(
            Action = "http://tempuri.org/IAccountManagementService/RegisterUser",
            ReplyAction = "http://tempuri.org/IAccountManagementService/RegisterUserResponse")]
        OperationResultContract RegisterUser(UserRegisterContract user);

        [OperationContract(
            Action = "http://tempuri.org/IAccountManagementService/RegisterUser",
            ReplyAction = "http://tempuri.org/IAccountManagementService/RegisterUserResponse")]
        Task<OperationResultContract> RegisterUserAsync(UserRegisterContract user);
    }
}
