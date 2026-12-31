using System;
using System.ServiceModel;
using Model.GameServices;
using Model.Security;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Model.Services
{
    /// <summary>Builds lobby collaborators over the configured and authenticated WCF endpoint.</summary>
    public sealed class LobbyClientDependencyFactory : ILobbyClientDependencyFactory
    {
        private const string EndpointConfigurationName = "NetTcpBinding_ILobbyService";

        private readonly ILoggerService _logger;

        public LobbyClientDependencyFactory(ILoggerService logger)
        {
            _logger = logger;
        }

        /// <inheritdoc />
        public ILobbyServiceClient CreateServiceClient(ILobbyServiceCallback callback)
        {
            EndpointAddress endpointAddress = ServerEndpointConfig.BuildEndpointAddress(
                ServerEndpointConfig.LobbyServicePath);
            var client = new LobbyServiceClient(new InstanceContext(callback), EndpointConfigurationName,
                endpointAddress);
            client.Endpoint.EndpointBehaviors.Add(new AccountSessionEndpointBehavior());
            return client;
        }

        /// <inheritdoc />
        public ILobbyMatchClient CreateMatchClient(Func<ILobbyServiceClient> clientAccessor,
            Action ensureClientIsOpen)
        {
            return new LobbyMatchClient(clientAccessor, ensureClientIsOpen, _logger);
        }

        /// <inheritdoc />
        public IWcfFaultHandler CreateFaultHandler(Action<AuthenticationErrorType> connectionErrorNotifier)
        {
            return new WcfFaultHandler(_logger, connectionErrorNotifier);
        }
    }
}
