using System.ServiceModel;
using System.Threading.Tasks;
using Model.Security;
using UserContract = Model.GameServices.User;

namespace Model.Services
{
    /// <summary>
    /// Calls the guest operation of the login service and attaches the current token, so that a guest whose session
    /// is still active keeps the same identity.
    /// </summary>
    internal sealed class GuestSessionChannel : ClientBase<IGuestSessionService>, IGuestSessionChannel
    {
        private const string EndpointConfigurationName = "NetTcpBinding_IGuestSessionService";

        internal GuestSessionChannel()
            : base(EndpointConfigurationName,
                ServerEndpointConfig.BuildEndpointAddress(ServerEndpointConfig.UserLoginServicePath))
        {
            Endpoint.EndpointBehaviors.Add(new AccountSessionEndpointBehavior());
        }

        public Task<UserContract> StartGuestSessionAsync()
        {
            return Channel.StartGuestSessionAsync();
        }
    }
}
