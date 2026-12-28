using System.ServiceModel;
using Model.PlayerProfileService;

namespace Model.Services
{
    /// <summary>Creates player profile channel factories from the configured protected endpoint.</summary>
    public sealed class PlayerProfileChannelFactory : IPlayerProfileChannelFactory
    {
        private const string EndpointConfigurationName = "PlayerProfileEndpoint";

        /// <inheritdoc />
        public ChannelFactory<IPlayerProfileService> CreateChannelFactory()
        {
            EndpointAddress endpointAddress = ServerEndpointConfig.BuildEndpointAddress(
                ServerEndpointConfig.PlayerProfileServicePath);
            return new ChannelFactory<IPlayerProfileService>(EndpointConfigurationName, endpointAddress);
        }
    }
}
