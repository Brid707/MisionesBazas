using System.ServiceModel;
using Model.IFriendShipService;
using Model.Security;

namespace Model.Services
{
    /// <summary>Builds friendship proxies over the configured and authenticated WCF endpoint.</summary>
    public sealed class FriendshipServiceClientFactory : IFriendshipServiceClientFactory
    {
        private const string EndpointConfigurationName = "NetTcpBinding_IFriendshipService";

        /// <inheritdoc />
        public IFriendshipServiceClient CreateServiceClient(IFriendshipServiceCallback callback)
        {
            EndpointAddress endpointAddress = ServerEndpointConfig.BuildEndpointAddress(
                ServerEndpointConfig.FriendshipServicePath);
            var client = new FriendshipServiceClient(new InstanceContext(callback), EndpointConfigurationName,
                endpointAddress);
            client.Endpoint.EndpointBehaviors.Add(new AccountSessionEndpointBehavior());
            return client;
        }
    }
}
