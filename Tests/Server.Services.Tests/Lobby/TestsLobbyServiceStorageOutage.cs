using System;
using System.ServiceModel;
using System.ServiceModel.Channels;
using Application;
using Application.Models;
using Application.Ports;
using Domain;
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
    /// <summary>Verifies through a local WCF host that signed-in accounts keep playing without storage.</summary>
    [TestFixture]
    public sealed class TestsLobbyServiceStorageOutage
    {
        private const string LobbyCode = "AB3K9";
        private const string EndpointAddressPrefix = "net.pipe://localhost/lobby-outage-";
        private const string SessionHeaderName = "AccountSessionToken";
        private const string SessionHeaderNamespace = "urn:misiones-bazas:account-session";
        private const string HostUsername = "OutageHost";
        private const string PlayerUsername = "OutagePlayer";
        private const string EnglishCultureName = "en-US";
        private const string ProfanityExpression = "badword";
        private const string CleanMessage = "hola equipo";
        private const int HostUserId = 611;
        private const int PlayerUserId = 612;
        private const int DepartureTimeoutMilliseconds = 10000;
        private const int PollingIntervalMilliseconds = 20;

        private bool _isStorageAvailable;
        private LobbyUseCase _lobbyUseCase;
        private ServiceHost _serviceHost;
        private DuplexChannelFactory<ILobbyService> _channelFactory;
        private ILobbyService _hostClient;
        private ILobbyService _playerClient;
        private string _hostToken;
        private string _playerToken;

        [SetUp]
        public void SetUp()
        {
            _isStorageAvailable = true;
            IChatInfractionRepository infractions = CreateInfractionRepository();
            IUserRepository users = CreateUserRepository();
            IAccountOperationLock accountOperations = CreateAccountLock();
            var accountSessions = new AuthenticatedAccountSessionRegistry();
            var accountAccess = new AccountAccessPolicy(new AccountAccessDependencyContext
            {
                AccountSessionRegistry = accountSessions,
                ChatInfractionRepository = infractions,
                UserRepository = users,
                AccountOperations = accountOperations,
                SystemClock = Substitute.For<ISystemClock>()
            }, Substitute.For<ILoggerService>());
            ILobbyCodeGenerator codeGenerator = Substitute.For<ILobbyCodeGenerator>();
            codeGenerator.GenerateCode().Returns(LobbyCode);
            _lobbyUseCase = new LobbyUseCase(new LobbyUseCaseDependencyContext
            {
                AccountOperations = accountOperations,
                AccountSessions = accountSessions,
                LobbyHostSelection = Substitute.For<ILobbyHostSelection>(),
                MatchUseCase = Substitute.For<IMatchUseCase>(),
                LobbyCodeGenerator = codeGenerator,
                IdentifierGenerator = Substitute.For<IIdentifierGenerator>()
            }, Substitute.For<ILoggerService>());
            OpenServiceHost(accountAccess, CreateChatUseCase(infractions));
            _hostToken = accountAccess.CreateAllowedAccountSession(HostUserId);
            _playerToken = accountAccess.CreateAllowedAccountSession(PlayerUserId);
            _hostClient = _channelFactory.CreateChannel();
            _playerClient = _channelFactory.CreateChannel();
        }

        [TearDown]
        public void TearDown()
        {
            _channelFactory.Abort();
            _serviceHost.Abort();
        }

        [Test]
        public void CreateLobby_StorageUnavailable_CreatesRoomWithSessionUsername()
        {
            _isStorageAvailable = false;

            CreateRoom();

            Assert.That(_lobbyUseCase.GetParticipantUsername(LobbyCode, HostUserId), Is.EqualTo(HostUsername));
        }

        [Test]
        public void JoinLobbyByCode_StorageUnavailable_AddsPlayerWithSessionUsername()
        {
            CreateRoom();
            _isStorageAvailable = false;

            JoinRoom();

            Assert.That(_lobbyUseCase.GetParticipantUsername(LobbyCode, PlayerUserId), Is.EqualTo(PlayerUsername));
        }

        [Test]
        public void SetPlayerReadyStatus_StorageUnavailable_KeepsChannelOpen()
        {
            CreateRoom();
            JoinRoom();
            _isStorageAvailable = false;

            SendAsPlayer(client => client.SetPlayerReadyStatus(LobbyCode, PlayerUserId, true));
            JoinRoom();

            Assert.That(((ICommunicationObject)_playerClient).State, Is.EqualTo(CommunicationState.Opened));
        }

        [Test]
        public void GetPlayerMatch_StorageUnavailable_KeepsChannelOpen()
        {
            CreateRoom();
            JoinRoom();
            _isStorageAvailable = false;

            ExceptionCapture.Capture<FaultException<MatchAccessFault>>(
                () => SendAsPlayer(client => client.GetPlayerMatch(LobbyCode, PlayerUserId)));

            Assert.That(((ICommunicationObject)_playerClient).State, Is.EqualTo(CommunicationState.Opened));
        }

        [Test]
        public void GetPlayerMatch_StorageUnavailable_KeepsPlayerAuthorized()
        {
            CreateRoom();
            JoinRoom();
            _isStorageAvailable = false;

            FaultException<MatchAccessFault> failure = ExceptionCapture.Capture<FaultException<MatchAccessFault>>(
                () => SendAsPlayer(client => client.GetPlayerMatch(LobbyCode, PlayerUserId)));

            Assert.That(failure?.Detail.FailureReason, Is.EqualTo(MatchAccessFailureReason.MatchUnavailable));
        }

        [Test]
        public void SendLobbyChatMessage_CleanMessageWithoutStorage_AcceptsMessage()
        {
            CreateRoom();
            JoinRoom();
            _isStorageAvailable = false;

            LobbyChatMessageSubmissionOutcome outcome = SendChatMessage(CleanMessage);

            Assert.That(outcome.IsChatMessageAccepted, Is.True);
        }

        [Test]
        public void SendLobbyChatMessage_ProfaneMessageWithoutStorage_ReportsModerationUnavailable()
        {
            CreateRoom();
            JoinRoom();
            _isStorageAvailable = false;

            LobbyChatMessageSubmissionOutcome outcome = SendChatMessage(ProfanityExpression);

            Assert.That(outcome.ChatMessageRejectionReason,
                Is.EqualTo(LobbyChatMessageRejectionReason.ChatModerationUnavailable));
        }

        [TestCase(CleanMessage)]
        [TestCase(ProfanityExpression)]
        public void SendLobbyChatMessage_StorageUnavailable_KeepsPlayerInRoom(string messageText)
        {
            CreateRoom();
            JoinRoom();
            _isStorageAvailable = false;

            SendChatMessage(messageText);

            Assert.That(_lobbyUseCase.GetParticipantUsername(LobbyCode, PlayerUserId), Is.EqualTo(PlayerUsername));
        }

        [TestCase(CleanMessage)]
        [TestCase(ProfanityExpression)]
        public void SendLobbyChatMessage_StorageUnavailable_KeepsChannelOpen(string messageText)
        {
            CreateRoom();
            JoinRoom();
            _isStorageAvailable = false;

            SendChatMessage(messageText);

            Assert.That(((ICommunicationObject)_playerClient).State, Is.EqualTo(CommunicationState.Opened));
        }

        [Test]
        public void LeaveLobby_StorageUnavailable_KeepsChannelOpen()
        {
            CreateRoom();
            JoinRoom();
            _isStorageAvailable = false;

            SendAsPlayer(client => client.LeaveLobby(LobbyCode, PlayerUserId));
            JoinRoom();

            Assert.That(((ICommunicationObject)_playerClient).State, Is.EqualTo(CommunicationState.Opened));
        }

        [Test]
        public void LeaveLobby_StorageUnavailable_RemovesPlayerFromRoom()
        {
            CreateRoom();
            JoinRoom();
            _isStorageAvailable = false;

            SendAsPlayer(client => client.LeaveLobby(LobbyCode, PlayerUserId));

            Assert.That(() => _lobbyUseCase.GetParticipantUsername(LobbyCode, PlayerUserId),
                Is.Null.After(DepartureTimeoutMilliseconds, PollingIntervalMilliseconds));
        }

        private void CreateRoom()
        {
            SendWithToken(_hostClient, _hostToken,
                client => client.CreateLobby(HostUserId, new LobbyConfigurationRequest()));
        }

        private void JoinRoom()
        {
            SendAsPlayer(client => client.JoinLobbyByCode(LobbyCode, PlayerUserId));
        }

        private LobbyChatMessageSubmissionOutcome SendChatMessage(string messageText)
        {
            var submission = new LobbyChatMessageSubmission
            {
                ChatMessageSubmissionId = Guid.NewGuid(),
                LobbyCode = LobbyCode,
                OriginalChatMessageText = messageText
            };
            LobbyChatMessageSubmissionOutcome outcome = null;
            SendAsPlayer(client => outcome = client.SendLobbyChatMessage(submission));

            return outcome;
        }

        private void SendAsPlayer(Action<ILobbyService> request)
        {
            SendWithToken(_playerClient, _playerToken, request);
        }

        private static void SendWithToken(ILobbyService client, string sessionToken, Action<ILobbyService> request)
        {
            using (new OperationContextScope((IContextChannel)client))
            {
                OperationContext.Current.OutgoingMessageHeaders.Add(MessageHeader.CreateHeader(SessionHeaderName,
                    SessionHeaderNamespace, sessionToken));
                request(client);
            }
        }

        private void OpenServiceHost(IAccountAccessPolicy accountAccess, ILobbyChatMessageUseCase chatMessageUseCase)
        {
            IMatchClock matchClock = Substitute.For<IMatchClock>();
            var dependencies = new LobbyServiceDependencyContext
            {
                LobbyUseCase = _lobbyUseCase,
                ChatMessageUseCase = chatMessageUseCase,
                AccountAccessPolicy = accountAccess,
                GuestCredentialRegistry = Substitute.For<IGuestParticipantCredentialRegistry>(),
                ConnectionRegistry = new LobbyConnectionRegistry(matchClock),
                MatchClock = matchClock
            };
            string endpointAddress = EndpointAddressPrefix + Guid.NewGuid();
            _serviceHost = new ServiceHost(typeof(LobbyService));
            _serviceHost.Description.Behaviors.Add(new DependencyInjectionServiceBehavior(
                new FuncInstanceProvider<LobbyService>(
                    () => new LobbyService(dependencies, Substitute.For<ILoggerService>()))));
            _serviceHost.AddServiceEndpoint(typeof(ILobbyService), new NetNamedPipeBinding(), endpointAddress);
            _serviceHost.Open();
            _channelFactory = new DuplexChannelFactory<ILobbyService>(
                new InstanceContext(Substitute.For<ILobbyCallback>()), new NetNamedPipeBinding(), endpointAddress);
        }

        private IChatInfractionRepository CreateInfractionRepository()
        {
            IChatInfractionRepository infractions = Substitute.For<IChatInfractionRepository>();
            infractions.GetAccountInfractionState(Arg.Any<int>()).Returns(_ => ReadInfractionState());
            infractions.ExecuteUnderAccountLock(Arg.Any<int>(),
                Arg.Any<Func<IChatInfractionTransactionContext, ChatInfractionRecord>>())
                .Returns(_ => throw new ChatModerationPersistenceException());

            return infractions;
        }

        private ChatAccountInfractionState ReadInfractionState()
        {
            if (!_isStorageAvailable)
            {
                throw new ChatModerationPersistenceException();
            }

            return new ChatAccountInfractionState();
        }

        private IUserRepository CreateUserRepository()
        {
            IUserRepository users = Substitute.For<IUserRepository>();
            users.GetUserById(Arg.Any<int>()).Returns(callInfo => ReadAccount(callInfo.Arg<int>()));

            return users;
        }

        private UserAccount ReadAccount(int userId)
        {
            if (!_isStorageAvailable)
            {
                throw new InvalidOperationException();
            }

            return new UserAccount
            {
                IdUser = userId,
                Username = userId == HostUserId ? HostUsername : PlayerUsername
            };
        }

        private static IAccountOperationLock CreateAccountLock()
        {
            IAccountOperationLock accountOperations = Substitute.For<IAccountOperationLock>();
            accountOperations.ExecuteUnderAccountLock(Arg.Any<int>(), Arg.Any<Func<string>>())
                .Returns(callInfo => callInfo.Arg<Func<string>>()());
            accountOperations.ExecuteUnderAccountLock(Arg.Any<int>(), Arg.Any<Func<LobbyActionOutcome>>())
                .Returns(callInfo => callInfo.Arg<Func<LobbyActionOutcome>>()());

            return accountOperations;
        }

        private static LobbyChatMessageUseCase CreateChatUseCase(IChatInfractionRepository infractions)
        {
            ProhibitedChatExpression[] expressions =
            {
                new ProhibitedChatExpression
                {
                    ExpressionText = ProfanityExpression,
                    ExpressionCultureName = EnglishCultureName,
                    InfractionCategory = ChatInfractionCategory.Profanity
                }
            };
            var preparation = new ChatModerationPreparation
            {
                Expressions = expressions,
                MessageModerator = new ChatMessageModerator(expressions)
            };

            return new LobbyChatMessageUseCase(preparation, infractions, Substitute.For<ILoggerService>());
        }
    }
}
