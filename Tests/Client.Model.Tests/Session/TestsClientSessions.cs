using System;
using System.Linq;
using Model.Services;
using Model.Session;
using NSubstitute;
using NUnit.Framework;

namespace Client.Model.Tests.Session
{
    [TestFixture]
    [NonParallelizable]
    public sealed class TestsClientSessions
    {
        private IFriendshipClient _friendshipClient;
        private IFriendsRequestClient _requestClient;
        private ILobbyClient _lobbyClient;

        [SetUp]
        public void SetUp()
        {
            _friendshipClient = Substitute.For<IFriendshipClient>();
            _requestClient = Substitute.For<IFriendsRequestClient>();
            _lobbyClient = Substitute.For<ILobbyClient>();
            FriendshipSession.Current.ConfigureClients(() => _friendshipClient, () => _requestClient);
            LobbySession.Current.ConfigureClient(() => _lobbyClient);
        }

        [TearDown]
        public void TearDown()
        {
            FriendshipSession.Current.ClearSession();
            LobbySession.Current.ClearLobby();
            UserSession.Current.ClearSession();
            _friendshipClient.Dispose();
            _requestClient.Dispose();
            _lobbyClient.Dispose();
        }

        [Test]
        public void FriendshipClient_FactoryConfigured_ReturnsCreatedClient()
        {
            Assert.That(FriendshipSession.Current.Client, Is.SameAs(_friendshipClient));
        }

        [Test]
        public void RequestClient_FactoryConfigured_ReturnsCreatedClient()
        {
            Assert.That(FriendshipSession.Current.RequestClient, Is.SameAs(_requestClient));
        }

        [Test]
        public void LobbyClient_FactoryConfigured_ReturnsCreatedClient()
        {
            Assert.That(LobbySession.Current.Client, Is.SameAs(_lobbyClient));
        }

        [Test]
        public void ClearLobby_ClientWasCreated_DisposesClient()
        {
            ILobbyClient client = LobbySession.Current.Client;

            LobbySession.Current.ClearLobby();

            Assert.That(client.ReceivedCalls().Count(call =>
                call.GetMethodInfo().Name == nameof(ILobbyClient.Dispose)), Is.EqualTo(1));
        }

        [Test]
        public void ClearLobby_SubscribedObserver_RaisesLobbyCleared()
        {
            bool hasRaisedEvent = false;
            EventHandler onLobbyCleared = (_, __) => hasRaisedEvent = true;
            LobbySession.Current.LobbyCleared += onLobbyCleared;

            LobbySession.Current.ClearLobby();
            LobbySession.Current.LobbyCleared -= onLobbyCleared;

            Assert.That(hasRaisedEvent, Is.True);
        }
    }
}
