using System.ServiceModel;
using Model.Services;
using NSubstitute;
using NUnit.Framework;
using ILobbyServiceCallback = Model.GameServices.ILobbyServiceCallback;
using LobbyServiceClient = Model.GameServices.LobbyServiceClient;

namespace Client.Model.Tests.Lobby
{
    [TestFixture]
    public sealed class TestsLobbyServiceClient
    {
        private const string UnusedEndpointAddress = "net.tcp://localhost:1/LobbyService";

        [Test]
        public void Closed_GeneratedClientIsAborted_NotifiesSubscriber()
        {
            bool hasNotified = false;
            var callbackContext = new InstanceContext(Substitute.For<ILobbyServiceCallback>());
            ILobbyServiceClient client = new LobbyServiceClient(callbackContext, new NetTcpBinding(),
                new EndpointAddress(UnusedEndpointAddress));
            client.Closed += (_, __) => hasNotified = true;

            client.Abort();

            Assert.That(hasNotified, Is.True);
        }
    }
}
