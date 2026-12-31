using System;
using System.Linq;
using System.ServiceModel;
using Application.Models;
using Application.Ports;
using Host.DependencyInjection;
using NSubstitute;
using NUnit.Framework;
using Services.Contracts;
using Services.DataContracts;
using Services.Security;
using Services.Services;
using TestSupport;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Server.Services.Tests.Lobby
{
    /// <summary>Verifies through a local WCF host the callback registration that requires a real session.</summary>
    [TestFixture]
    public sealed class TestsLobbyServiceChannels
    {
        private const string LobbyCode = "CHN51";
        private const string EndpointAddressPrefix = "net.pipe://localhost/lobby-channels-";
        private const int HostUserId = 511;
        private const int DisconnectionTimeoutMilliseconds = 10000;
        private const int PollingIntervalMilliseconds = 20;
        private const long LastLeaseMilliseconds = 5999;
        private const long ExpiredLeaseMilliseconds = 6000;

        private long _currentMilliseconds;
        private LobbyConnectionRegistry _connectionRegistry;
        private ServiceHost _serviceHost;
        private DuplexChannelFactory<ILobbyService> _channelFactory;
        private ILobbyService _client;

        [SetUp]
        public void SetUp()
        {
            _currentMilliseconds = 0;
            IMatchClock matchClock = Substitute.For<IMatchClock>();
            matchClock.GetTimestampMilliseconds().Returns(_ => _currentMilliseconds);
            _connectionRegistry = new LobbyConnectionRegistry(matchClock);
            LobbyServiceDependencyContext dependencies = CreateDependencies(matchClock);
            string endpointAddress = EndpointAddressPrefix + Guid.NewGuid();
            _serviceHost = new ServiceHost(typeof(LobbyService));
            _serviceHost.Description.Behaviors.Add(new DependencyInjectionServiceBehavior(
                new FuncInstanceProvider<LobbyService>(() => CreateService(dependencies))));
            _serviceHost.AddServiceEndpoint(typeof(ILobbyService), new NetNamedPipeBinding(), endpointAddress);
            _serviceHost.Open();
            _channelFactory = new DuplexChannelFactory<ILobbyService>(
                new InstanceContext(Substitute.For<ILobbyCallback>()), new NetNamedPipeBinding(), endpointAddress);
            _client = _channelFactory.CreateChannel();
        }

        [TearDown]
        public void TearDown()
        {
            _channelFactory.Abort();
            _serviceHost.Abort();
        }

        [Test]
        public void CreateLobby_ConnectedClient_RegistersCallback()
        {
            _client.CreateLobby(HostUserId, new LobbyConfigurationRequest());

            Assert.That(_connectionRegistry.GetRoomCallbacks(LobbyCode).Single().Key, Is.EqualTo(HostUserId));
        }

        [Test]
        public void CreateLobby_ClientChannelAborted_RemovesCallback()
        {
            _client.CreateLobby(HostUserId, new LobbyConfigurationRequest());

            ((ICommunicationObject)_client).Abort();

            Assert.That(() => _connectionRegistry.GetRoomCallbacks(LobbyCode),
                Is.Empty.After(DisconnectionTimeoutMilliseconds, PollingIntervalMilliseconds));
        }

        [Test]
        public void GetPlayerMatch_RegisteredClient_RenewsPresence()
        {
            _client.CreateLobby(HostUserId, new LobbyConfigurationRequest());
            _currentMilliseconds = LastLeaseMilliseconds;
            ExceptionCapture.Capture<FaultException>(() => _client.GetPlayerMatch(LobbyCode, HostUserId));
            _currentMilliseconds = ExpiredLeaseMilliseconds;

            MatchParticipantPresence presence = _connectionRegistry.ReadPresence(new MatchPresenceQuery
            {
                LobbyCode = LobbyCode,
                ParticipantUserIds = new[] { HostUserId }
            });

            Assert.That(presence.MissingParticipantUserIds, Is.Empty);
        }

        private LobbyServiceDependencyContext CreateDependencies(IMatchClock matchClock)
        {
            var room = new LobbyRoomData(LobbyCode, new LobbyParticipantData { IdUser = HostUserId },
                new LobbyConfiguration());
            ILobbyUseCase lobbyUseCase = Substitute.For<ILobbyUseCase>();
            lobbyUseCase.CreateLobby(HostUserId, Arg.Any<LobbyConfiguration>())
                .Returns(LobbyActionOutcome.CreateSucceeded(room));
            lobbyUseCase.DisconnectLobbyParticipant(LobbyCode, HostUserId)
                .Returns(LobbyActionOutcome.CreateDisbanded(room));
            IAccountAccessPolicy accountAccessPolicy = Substitute.For<IAccountAccessPolicy>();
            accountAccessPolicy.IsAccountOperationAllowed(HostUserId, Arg.Any<string>()).Returns(true);

            return new LobbyServiceDependencyContext
            {
                LobbyUseCase = lobbyUseCase,
                ChatMessageUseCase = Substitute.For<ILobbyChatMessageUseCase>(),
                AccountAccessPolicy = accountAccessPolicy,
                GuestCredentialRegistry = Substitute.For<IGuestParticipantCredentialRegistry>(),
                ConnectionRegistry = _connectionRegistry,
                MatchClock = matchClock
            };
        }

        private static LobbyService CreateService(LobbyServiceDependencyContext dependencies)
        {
            return new LobbyService(dependencies, Substitute.For<ILoggerService>());
        }
    }
}
