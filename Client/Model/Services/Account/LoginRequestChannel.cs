using System;
using System.ServiceModel;
using System.Threading.Tasks;

using Model.GameServices;

namespace Model.Services
{
    /// <summary>Adapts the generated login proxy while preserving its TLS settings and wire contract.</summary>
    internal sealed class LoginRequestChannel : UserLoginClient, ILoginRequestChannel
    {
        private const string EndpointConfigurationName = "NetTcpBinding_IUserLogin";

        internal LoginRequestChannel(IUserLoginCallback callback)
            : base(new InstanceContext(callback), EndpointConfigurationName,
                ServerEndpointConfig.BuildEndpointAddress(ServerEndpointConfig.UserLoginServicePath))
        {
        }

        // One attempt includes channel opening and the configured service-response budget (currently 5 + 15 seconds).
        public TimeSpan ResponseTimeout => Endpoint.Binding.OpenTimeout + Endpoint.Binding.SendTimeout;

        public Task OpenAsync()
        {
            ICommunicationObject channel = this;
            return Task.Factory.FromAsync(channel.BeginOpen, channel.EndOpen, null);
        }
    }
}
