using System;
using System.Linq;
using System.ServiceModel;
using System.Threading.Tasks;
using Model.Services;
using Model.Session;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions.Ports;
using ChatAccountBanNoticeContract = Model.GameServices.ChatAccountBanNotice;
using ILobbyServiceCallback = Model.GameServices.ILobbyServiceCallback;
using LobbyChatMessageSubmissionContract = Model.GameServices.LobbyChatMessageSubmission;
using LobbyChatMessageSubmissionOutcomeContract = Model.GameServices.LobbyChatMessageSubmissionOutcome;
using LobbyContract = Model.GameServices.Lobby;
using LobbyMessageContract = Model.GameServices.LobbyMessage;
using LobbyPlayerContract = Model.GameServices.LobbyPlayer;
using LobbyResultContract = Model.GameServices.LobbyResult;
using LobbyRoom = Model.Services.Lobby;
using LobbySettingsContract = Model.GameServices.LobbySettings;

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
        private const string MessageText = "Ready for launch";
        private const string GuestToken = "guest-token";
        private const byte PlayerLimit = 5;

        private static readonly DateTime EvaluatedAtUtc = new DateTime(2026, 1, 15, 0, 0, 0, DateTimeKind.Utc);

        private ILobbyClientDependencyFactory _dependencyFactory;
        private IWcfFaultHandler _faultHandler;
        private ILobbyServiceClient _connection;
        private ILobbyServiceClient _replacement;
        private ILobbyMatchClient _matchClient;
        private LobbyClient _client;

        [SetUp]
        public void SetUp()
        {
            _faultHandler = Substitute.For<IWcfFaultHandler>();
            _connection = Substitute.For<ILobbyServiceClient>();
            _replacement = Substitute.For<ILobbyServiceClient>();
            _matchClient = Substitute.For<ILobbyMatchClient>();
            _dependencyFactory = Substitute.For<ILobbyClientDependencyFactory>();
            _dependencyFactory.CreateFaultHandler(Arg.Any<Action<AuthenticationErrorType>>()).Returns(_faultHandler);
            _dependencyFactory.CreateMatchClient(Arg.Any<Func<ILobbyServiceClient>>(), Arg.Any<Action>())
                .Returns(_matchClient);
            _dependencyFactory.CreateServiceClient(Arg.Any<ILobbyServiceCallback>()).Returns(_connection);
            RunRequests<LobbyResultContract>();
            RunRequests<LobbyChatMessageSubmissionOutcomeContract>();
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
            _connection.JoinLobbyByCodeAsync(LobbyCode, UnassignedUserId).Returns(CreateGuestResponse());

            await _client.JoinLobbyByCodeAsync(LobbyCode, UnassignedUserId);

            Assert.That(UserSession.Current.CurrentUser.GuestSessionToken, Is.EqualTo(GuestToken));
        }

        [Test]
        public async Task CreateLobbyAsync_GuestCredentialIssued_PreservesCredentialAsync()
        {
            _connection.CreateLobbyAsync(UnassignedUserId, Arg.Any<LobbySettingsContract>())
                .Returns(CreateGuestResponse());

            await _client.CreateLobbyAsync(UnassignedUserId, new LobbySettings());

            Assert.That(UserSession.Current.CurrentUser.GuestSessionToken, Is.EqualTo(GuestToken));
        }

        [Test]
        public async Task CreateLobbyAsync_SelectedSettings_SendsSettingsToServerAsync()
        {
            var settings = new LobbySettings { PlayerLimit = PlayerLimit };
            _connection.CreateLobbyAsync(UserId,
                Arg.Is<LobbySettingsContract>(contract => contract.PlayerLimit == PlayerLimit))
                .Returns(CreateConfirmedResponse());

            LobbyResult result = await _client.CreateLobbyAsync(UserId, settings);

            Assert.That(result.IsSuccess, Is.True);
        }

        [Test]
        public async Task JoinLobbyByCodeAsync_TransportFails_ReturnsNullAsync()
        {
            _connection.JoinLobbyByCodeAsync(LobbyCode, UnassignedUserId)
                .Returns(Task.FromResult<LobbyResultContract>(null));

            LobbyResult result = await _client.JoinLobbyByCodeAsync(LobbyCode, UnassignedUserId);

            Assert.That(result, Is.Null);
        }

        [Test]
        public async Task UpdateLobbySettingsAsync_ServerConfirms_ReturnsRoomAsync()
        {
            var settings = new LobbySettings { PlayerLimit = PlayerLimit };
            _connection.UpdateLobbySettingsAsync(LobbyCode, UserId,
                Arg.Is<LobbySettingsContract>(contract => contract.PlayerLimit == PlayerLimit))
                .Returns(CreateConfirmedResponse());

            LobbyResult result = await _client.UpdateLobbySettingsAsync(LobbyCode, UserId, settings);

            Assert.That(result.Lobby.LobbyCode, Is.EqualTo(LobbyCode));
        }

        [Test]
        public async Task AuthorizeKickedPlayerReentryAsync_ServerAccepts_ReportsSuccessAsync()
        {
            _connection.AuthorizeKickedPlayerReentryAsync(LobbyCode, UserId, GuestUserId)
                .Returns(CreateConfirmedResponse());

            LobbyResult result = await _client.AuthorizeKickedPlayerReentryAsync(LobbyCode, UserId, GuestUserId);

            Assert.That(result.IsSuccess, Is.True);
        }

        [Test]
        public async Task SendLobbyChatMessageAsync_ServerAccepts_ReportsAcceptanceAsync()
        {
            var submission = new LobbyChatMessageSubmission { OriginalChatMessageText = MessageText };
            _connection.SendLobbyChatMessageAsync(Arg.Is<LobbyChatMessageSubmissionContract>(
                contract => contract.OriginalChatMessageText == MessageText))
                .Returns(new LobbyChatMessageSubmissionOutcomeContract { IsChatMessageAccepted = true });

            LobbyChatMessageSubmissionOutcome outcome = await _client.SendLobbyChatMessageAsync(submission);

            Assert.That(outcome.IsChatMessageAccepted, Is.True);
        }

        [Test]
        public async Task SendLobbyChatMessageAsync_TransportFails_ReturnsNullAsync()
        {
            _connection.SendLobbyChatMessageAsync(Arg.Any<LobbyChatMessageSubmissionContract>())
                .Returns(Task.FromResult<LobbyChatMessageSubmissionOutcomeContract>(null));

            LobbyChatMessageSubmissionOutcome outcome =
                await _client.SendLobbyChatMessageAsync(new LobbyChatMessageSubmission());

            Assert.That(outcome, Is.Null);
        }

        [Test]
        public void OnLobbyStateChanged_ServerConfirmsRoom_PublishesRoom()
        {
            LobbyRoom publishedLobby = null;
            _client.LobbyStateChanged += (_, e) => publishedLobby = e.ConfirmedLobby;

            _client.OnLobbyStateChanged(new LobbyContract { LobbyCode = LobbyCode });

            Assert.That(publishedLobby.LobbyCode, Is.EqualTo(LobbyCode));
        }

        [Test]
        public void OnPlayerJoinedLobby_ServerNotifies_PublishesParticipant()
        {
            int joinedUserId = UnassignedUserId;
            _client.PlayerJoined += (_, e) => joinedUserId = e.Player.IdUser;

            _client.OnPlayerJoinedLobby(new LobbyPlayerContract { IdUser = UserId });

            Assert.That(joinedUserId, Is.EqualTo(UserId));
        }

        [Test]
        public void OnChatAccountBanApplied_ServerNotifies_PublishesNotice()
        {
            ChatAccountBanNotice publishedNotice = null;
            _client.ChatAccountBanApplied += (_, e) => publishedNotice = e.ChatAccountBanNotice;

            _client.OnChatAccountBanApplied(new ChatAccountBanNoticeContract { EvaluatedAtUtc = EvaluatedAtUtc });

            Assert.That(publishedNotice.EvaluatedAtUtc, Is.EqualTo(EvaluatedAtUtc));
        }

        [Test]
        public void OnMatchReturnedToLobby_ServerNotifies_PublishesRoom()
        {
            LobbyRoom publishedLobby = null;
            _client.MatchReturnedToLobby += (_, e) => publishedLobby = e.UpdatedLobby;

            _client.OnMatchReturnedToLobby(new LobbyContract { LobbyCode = LobbyCode }, UserId);

            Assert.That(publishedLobby.LobbyCode, Is.EqualTo(LobbyCode));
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

            _client.OnReceiveLobbyChatMessage(new LobbyMessageContract());

            Assert.That(raisedEvents, Is.EqualTo(1));
        }

        [Test]
        public void OnReceiveLobbyChatMessage_MessageArrives_PublishesText()
        {
            string publishedText = null;
            _client.ChatMessageReceived += (_, e) => publishedText = e.Message.Message;

            _client.OnReceiveLobbyChatMessage(new LobbyMessageContract { Message = MessageText });

            Assert.That(publishedText, Is.EqualTo(MessageText));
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
        public void ConnectionErrorOccurred_ChannelFaults_ReportsCommunicationError()
        {
            AuthenticationErrorType? reportedError = null;
            _client.ConnectionErrorOccurred += (_, e) => reportedError = e.ErrorType;

            _connection.Faulted += Raise.Event<EventHandler>(_connection, EventArgs.Empty);

            Assert.That(reportedError, Is.EqualTo(AuthenticationErrorType.CommunicationError));
        }

        [Test]
        public void ConnectionErrorOccurred_ChannelCloses_ReportsCommunicationError()
        {
            AuthenticationErrorType? reportedError = null;
            _client.ConnectionErrorOccurred += (_, e) => reportedError = e.ErrorType;

            _connection.Closed += Raise.Event<EventHandler>(_connection, EventArgs.Empty);

            Assert.That(reportedError, Is.EqualTo(AuthenticationErrorType.CommunicationError));
        }

        [TestCase(CommunicationState.Faulted)]
        [TestCase(CommunicationState.Closed)]
        public async Task JoinLobbyByCodeAsync_ChannelIsUnusable_SendsRequestOnReplacementAsync(
            CommunicationState replacedState)
        {
            ConfigureChannelReplacement(replacedState);

            await _client.JoinLobbyByCodeAsync(LobbyCode, UserId);

            Assert.That(CountCalls(_replacement, nameof(ILobbyServiceClient.JoinLobbyByCodeAsync)), Is.EqualTo(1));
        }

        [Test]
        public async Task ConnectionErrorOccurred_ReplacementFaults_ReportsCommunicationErrorAsync()
        {
            AuthenticationErrorType? reportedError = null;
            ConfigureChannelReplacement(CommunicationState.Faulted);
            await _client.JoinLobbyByCodeAsync(LobbyCode, UserId);
            _client.ConnectionErrorOccurred += (_, e) => reportedError = e.ErrorType;

            _replacement.Faulted += Raise.Event<EventHandler>(_replacement, EventArgs.Empty);

            Assert.That(reportedError, Is.EqualTo(AuthenticationErrorType.CommunicationError));
        }

        [Test]
        public async Task JoinLobbyByCodeAsync_ChannelIsFaulted_AbortsReplacedChannelAsync()
        {
            ConfigureChannelReplacement(CommunicationState.Faulted);

            await _client.JoinLobbyByCodeAsync(LobbyCode, UserId);

            Assert.That(CountCalls(_connection, nameof(ILobbyServiceClient.Abort)), Is.EqualTo(1));
        }

        [Test]
        public async Task JoinLobbyByCodeAsync_AbortedChannelCloses_DoesNotReportConnectionErrorAsync()
        {
            int reportedErrors = 0;
            ConfigureChannelReplacement(CommunicationState.Faulted);
            _connection.When(connection => connection.Abort())
                .Do(_ => _connection.Closed += Raise.Event<EventHandler>(_connection, EventArgs.Empty));
            _client.ConnectionErrorOccurred += (_, _) => reportedErrors++;

            await _client.JoinLobbyByCodeAsync(LobbyCode, UserId);

            Assert.That(reportedErrors, Is.Zero);
        }

        [Test]
        public async Task ConnectionErrorOccurred_ReplacedChannelFaults_DoesNotReportErrorAsync()
        {
            int reportedErrors = 0;
            ConfigureChannelReplacement(CommunicationState.Faulted);
            await _client.JoinLobbyByCodeAsync(LobbyCode, UserId);
            _client.ConnectionErrorOccurred += (_, _) => reportedErrors++;

            _connection.Faulted += Raise.Event<EventHandler>(_connection, EventArgs.Empty);

            Assert.That(reportedErrors, Is.Zero);
        }

        [Test]
        public void Dispose_ClientIsOpen_ReleasesMatchClient()
        {
            _client.Dispose();

            Assert.That(CountMatchCalls(nameof(IDisposable.Dispose)), Is.EqualTo(1));
        }

        private void RunRequests<TResponse>()
        {
            _faultHandler.ExecuteAsync(Arg.Any<Func<Task<TResponse>>>(), Arg.Any<string>())
                .Returns(callInfo => callInfo.Arg<Func<Task<TResponse>>>()());
        }

        private void ConfigureChannelReplacement(CommunicationState replacedState)
        {
            _connection.State.Returns(replacedState);
            _dependencyFactory.CreateServiceClient(Arg.Any<ILobbyServiceCallback>()).Returns(_replacement);
        }

        private static LobbyResultContract CreateGuestResponse()
        {
            return new LobbyResultContract { GuestUserId = GuestUserId, GuestSessionToken = GuestToken };
        }

        private static LobbyResultContract CreateConfirmedResponse()
        {
            return new LobbyResultContract
            {
                IsSuccess = true,
                Lobby = new LobbyContract { LobbyCode = LobbyCode }
            };
        }

        private static int CountCalls(ILobbyServiceClient connection, string methodName)
        {
            return connection.ReceivedCalls().Count(call => call.GetMethodInfo().Name == methodName);
        }

        private int CountMatchCalls(string methodName)
        {
            return _matchClient.ReceivedCalls().Count(call => call.GetMethodInfo().Name == methodName);
        }
    }
}
