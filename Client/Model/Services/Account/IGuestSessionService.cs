using System.ServiceModel;
using System.Threading.Tasks;
using UserContract = Model.GameServices.User;

namespace Model.Services
{
    /// <summary>
    /// Declares only the guest operation of the login contract published by the server, so that the generated login
    /// proxy does not have to be regenerated. The contract and operation names must match the published ones.
    /// </summary>
    [ServiceContract(Name = "IUserLogin")]
    internal interface IGuestSessionService
    {
        [OperationContract(Name = "StartGuestSession")]
        Task<UserContract> StartGuestSessionAsync();
    }
}
