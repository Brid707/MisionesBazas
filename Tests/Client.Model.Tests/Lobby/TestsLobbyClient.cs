using System;
using System.Linq;
using System.ServiceModel;
using System.Threading.Tasks;
using Model.GameServices;
using Model.Services;
using Model.Session;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Client.Model.Tests.Lobby
{
    [TestFixture]
    [NonParallelizable]
    public sealed class TestsLobbyClient
    {
        private const int UserId = 7;
        private const int UnassignedUserId = 0;
        private const int GuestUserId = -15;
        private const long MatchVersion = 12;
        private const string LobbyCode = "ABC123";
        private const string GuestToken = "guest-token";
        private const string UnusedEndpointAddress = "net.tcp://localhost:1/LobbyService";
        private ILobbyClientDependencyFactory _dependencyFactory;
        private IWcfFaultHandler _faultHandler;
        private ILobbyMatchClient _matchClient;
        private LobbyClient _client;

        [SetUp]
        public void SetUp()
        {
            _faultHandler = Substitute.For<IWcfFaultHandler>();
            _matchClient = Substitute.For<ILobbyMatchClient>();
            _dependencyFactory = Substitute.For<ILobbyClientDependencyFactory>();
            _dependencyFactory.CreateFaultHandler(Arg.Any<Action<AuthenticationErrorType>>()).Returns(_faultHandler);
            _dependencyFactory.CreateMatchClient(Arg.Any<Func<LobbyServiceClient>>(), Arg.Any<Action>())
                .Returns(_matchClient);
            _dependencyFactory.CreateServiceClient(Arg.Any<ILobbyServiceCallback>()).Returns(callInfo =>
                new LobbyServiceClient(new InstanceContext(callInfo.Arg<ILobbyServiceCallback>()),
                    new NetTcpBinding(), new EndpointAddress(UnusedEndpointAddress)));
            _client = new LobbyClient(Substitute.For<ILoggerService>(), _dependencyFactory);
            UserSession.Current.SetUser(new UserSessionData { IdUser = UnassignedUserId });
        }

        [TearDown]
        public void TearDown()
        {
            _client.Dispose();
            _matchClient.Dispose();
            UserSession.Current.ClearSession();
        }

        [Test]
        public async Task JoinLobbyByCodeAsync_GuestCredentialIssued_PreservesCredentialAsync()
        {
            ConfigureLobbyResponse(new LobbyResult { GuestUserId = GuestUserId, GuestSessionToken = GuestToken });

            await _client.JoinLobbyByCodeAsync(LobbyCode, UnassignedUserId);

            Assert.That(UserSession.Current.CurrentUser.GuestSessionToken, Is.EqualTo(GuestToken));
        }

        [Test]
        public async Task CreateLobbyAsync_GuestCredentialIssued_PreservesCredentialAsync()
        {
            ConfigureLobbyResponse(new LobbyResult { GuestUserId = GuestUserId, GuestSessionToken = GuestToken });

            await _client.CreateLobbyAsync(UnassignedUserId, new LobbySettings());

            Assert.That(UserSession.Current.CurrentUser.GuestSessionToken, Is.EqualTo(GuestToken));
        }

        [Test]
        public async Task JoinLobbyByCodeAsync_TransportFails_ReturnsNullAsync()
        {
            ConfigureLobbyResponse(null);

            LobbyResult result = await _client.JoinLobbyByCodeAsync(LobbyCode, UnassignedUserId);

            Assert.That(result, Is.Null);
        }

        [Test]
        public void OnReceiveLobbyChatMessage_MessageIsNull_DoesNotRaiseEvent()
        {
            int raisedEvents = 0;
            _client.ChatMessageReceived += (_, _) => raisedEvents++;

            _client.OnReceiveLobbyChatMessage(null);

            Assert.That(raisedEvents, Is.Zero);
        }

        [Test]
        public void OnReceiveLobbyChatMessage_MessageArrives_RaisesEvent()
        {
            int raisedEvents = 0;
            _client.ChatMessageReceived += (_, _) => raisedEvents++;

            _client.OnReceiveLobbyChatMessage(new LobbyMessage());

            Assert.That(raisedEvents, Is.EqualTo(1));
        }

        [Test]
        public void MatchStateChanged_MatchClientPublishesChange_ForwardsVersion()
        {
            long receivedVersion = 0;
            _client.MatchStateChanged += (_, e) => receivedVersion = e.MatchStateVersion;

            _matchClient.MatchStateChanged += Raise.EventWith(new MatchStateChangedEventArgs(MatchVersion));

            Assert.That(receivedVersion, Is.EqualTo(MatchVersion));
        }

        [Test]
        public void OnMatchReturnedToLobby_ServerNotifies_ResetsObservedMatch()
        {
            _client.OnMatchReturnedToLobby(null, UserId);

            Assert.That(CountMatchCalls(nameof(ILobbyMatchClient.ResetObservedMatch)), Is.EqualTo(1));
        }

        [Test]
        public void Dispose_ClientIsOpen_ReleasesMatchClient()
        {
            _client.Dispose();

            Assert.That(CountMatchCalls(nameof(IDisposable.Dispose)), Is.EqualTo(1));
        }

        private void ConfigureLobbyResponse(LobbyResult response)
        {
            _faultHandler.ExecuteAsync(Arg.Any<Func<Task<LobbyResult>>>(), Arg.Any<string>())
                .Returns(Task.FromResult(response));
        }

        private int CountMatchCalls(string methodName)
        {
            return _matchClient.ReceivedCalls().Count(call => call.GetMethodInfo().Name == methodName);
        }
    }
}
