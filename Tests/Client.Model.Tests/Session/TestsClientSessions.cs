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
        private const string GuestToken = "guest-token";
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

        [TestCase(null)]
        [TestCase("")]
        public void PreserveGuestSessionToken_TokenIsEmpty_KeepsPreviousToken(string emptyToken)
        {
            UserSession.Current.SetUser(new UserSessionData { GuestSessionToken = GuestToken });

            UserSession.Current.PreserveGuestSessionToken(emptyToken);

            Assert.That(UserSession.Current.CurrentUser.GuestSessionToken, Is.EqualTo(GuestToken));
        }

        [Test]
        public void PreserveGuestSessionToken_NoActiveUser_LeavesSessionEmpty()
        {
            UserSession.Current.ClearSession();

            UserSession.Current.PreserveGuestSessionToken(GuestToken);

            Assert.That(UserSession.Current.CurrentUser, Is.Null);
        }
    }
}
