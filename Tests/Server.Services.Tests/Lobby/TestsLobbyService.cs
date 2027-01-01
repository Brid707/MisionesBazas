using System;
using System.Linq;
using System.ServiceModel;
using Application.Models;
using Application.Ports;
using NSubstitute;
using NUnit.Framework;
using Services.Contracts;
using Services.DataContracts;
using Services.Security;
using Services.Services;
using TestSupport;
using TrickTakingMissions.Logging.Abstractions.Ports;
using ContractRadioMarker = Services.DataContracts.RadioCommunicationMarker;

namespace Server.Services.Tests.Lobby
{
    [TestFixture]
    public sealed class TestsLobbyService
    {
        private const int ForgedGuestUserId = -4321;
        private const int AssignedGuestUserId = -15;
        private const int AccountUserId = 51;
        private const int TargetUserId = 52;
        private const long MatchStateVersion = 7;
        private const int MaximumActionMessagesPerSecond = 8;
        private const int MessagesBeforeLastAllowed = MaximumActionMessagesPerSecond - 1;
        private const long NextWindowMilliseconds = 1000;
        private const string LobbyCode = "GST22";
        private const string GuestToken = "guest-token";
        private const string ParticipantNotAllowedFault = "ParticipantNotAllowed";
        private const string LobbyHostRequiredFault = "LobbyHostRequired";
        private const string ParticipantNotInLobbyFault = "ParticipantNotInLobby";
        private const string ConnectionLostReason = "ConnectionLost";
        private const string OtherSessionId = "session-foreign";
        private const string UnnormalizedLobbyCode = "\r\n gst22 ";
        private const string ForgedLobbyCode = "GST22\r\nWARN Forged log entry";
        private const string LobbyCodeWithInnerLineBreak = "GS\r\n2";
        private const string MatchUnavailableFault = "MatchUnavailable";
        private const string UnrecognizedLobbyCodeText = "unrecognized";

        private static readonly Exception[] CallbackFailures = { new TimeoutException(), new CommunicationException() };

        private IAccountAccessPolicy _accountAccessPolicy;
        private ILobbyUseCase _lobbyUseCase;
        private IMatchClock _matchClock;
        private LobbyConnectionRegistry _connectionRegistry;
        private ILoggerService _logger;
        private LobbyService _service;

        [SetUp]
        public void SetUp()
        {
            LobbyActionOutcome rejection = LobbyActionOutcome.CreateFailed(
                Application.Models.LobbyFailureReason.LobbyNotFound);
            _lobbyUseCase = Substitute.For<ILobbyUseCase>();
            _lobbyUseCase.JoinLobby(Arg.Any<string>(), Arg.Any<int>()).Returns(rejection);
            _lobbyUseCase.CreateLobby(Arg.Any<int>(), Arg.Any<LobbyConfiguration>()).Returns(rejection);
            _accountAccessPolicy = Substitute.For<IAccountAccessPolicy>();
            _accountAccessPolicy.IsAccountOperationAllowed(AccountUserId, Arg.Any<string>()).Returns(true);
            IGuestParticipantCredentialRegistry credentialRegistry =
                Substitute.For<IGuestParticipantCredentialRegistry>();
            credentialRegistry.ResolveOrIssueCredential(Arg.Any<string>())
                .Returns(new GuestParticipantCredential(AssignedGuestUserId, GuestToken, default));
            _lobbyUseCase.KickPlayer(LobbyCode, AccountUserId, TargetUserId).Returns(rejection);
            _lobbyUseCase.DisconnectLobbyParticipant(LobbyCode, AccountUserId).Returns(rejection);
            _matchClock = Substitute.For<IMatchClock>();
            _connectionRegistry = new LobbyConnectionRegistry(_matchClock);
            _logger = Substitute.For<ILoggerService>();
            _service = new LobbyService(new LobbyServiceDependencyContext
            {
                LobbyUseCase = _lobbyUseCase,
                ChatMessageUseCase = Substitute.For<ILobbyChatMessageUseCase>(),
                AccountAccessPolicy = _accountAccessPolicy,
                GuestCredentialRegistry = credentialRegistry,
                ConnectionRegistry = _connectionRegistry,
                MatchClock = _matchClock
            }, _logger);
        }

        [Test]
        public void JoinLobbyByCode_ForgedGuestIdentifier_JoinsWithServerIdentifier()
        {
            _service.JoinLobbyByCode(LobbyCode, ForgedGuestUserId);

            Assert.That(() => _lobbyUseCase.Received().JoinLobby(LobbyCode, AssignedGuestUserId), Throws.Nothing);
        }

        [Test]
        public void CreateLobby_ForgedGuestIdentifier_CreatesWithServerIdentifier()
        {
            _service.CreateLobby(ForgedGuestUserId, new LobbyConfigurationRequest());

            Assert.That(() => _lobbyUseCase.Received().CreateLobby(AssignedGuestUserId, Arg.Any<LobbyConfiguration>()),
                Throws.Nothing);
        }

        [Test]
        public void JoinLobbyByCode_ForgedGuestIdentifier_ReturnsAssignedIdentifier()
        {
            LobbyResult entryDecision = _service.JoinLobbyByCode(LobbyCode, ForgedGuestUserId);

            Assert.That(entryDecision.GuestUserId, Is.EqualTo(AssignedGuestUserId));
        }

        [Test]
        public void JoinLobbyByCode_ForgedGuestIdentifier_ReturnsIssuedToken()
        {
            LobbyResult entryDecision = _service.JoinLobbyByCode(LobbyCode, ForgedGuestUserId);

            Assert.That(entryDecision.GuestSessionToken, Is.EqualTo(GuestToken));
        }

        [Test]
        public void JoinLobbyByCode_RegisteredAccount_DoesNotReturnGuestToken()
        {
            LobbyResult entryDecision = _service.JoinLobbyByCode(LobbyCode, AccountUserId);

            Assert.That(entryDecision.GuestSessionToken, Is.Null);
        }

        [Test]
        public void LeaveLobby_GuestIdentifierWithoutToken_ThrowsParticipantNotAllowedFault()
        {
            TestDelegate leaveWithoutToken = () => _service.LeaveLobby(LobbyCode, ForgedGuestUserId);

            Assert.That(leaveWithoutToken,
                Throws.TypeOf<FaultException>().With.Message.EqualTo(ParticipantNotAllowedFault));
        }

        [Test]
        public void SubmitRadioCommunication_LastAllowedSessionMessage_ContinuesToParticipantValidation()
        {
            ConsumeSessionMessages(MessagesBeforeLastAllowed);

            FaultException<MatchAccessFault> fault = CaptureRadioFault();

            Assert.That(fault.Detail.FailureReason, Is.EqualTo(MatchAccessFailureReason.ParticipantNotAllowed));
        }

        [Test]
        public void SubmitRadioCommunication_SessionLimitExceeded_ReportsRequestLimitReached()
        {
            ConsumeSessionMessages(MaximumActionMessagesPerSecond);

            FaultException<MatchAccessFault> fault = CaptureRadioFault();

            Assert.That(fault.Detail.FailureReason, Is.EqualTo(MatchAccessFailureReason.RequestLimitReached));
        }

        [Test]
        public void SubmitRadioCommunication_NextSessionWindow_ContinuesToParticipantValidation()
        {
            ConsumeSessionMessages(MaximumActionMessagesPerSecond);
            _matchClock.GetTimestampMilliseconds().Returns(NextWindowMilliseconds);

            FaultException<MatchAccessFault> fault = CaptureRadioFault();

            Assert.That(fault.Detail.FailureReason, Is.EqualTo(MatchAccessFailureReason.ParticipantNotAllowed));
        }

        [Test]
        public void PublishMatchStateChange_OpenedChannel_NotifiesStateVersion()
        {
            ILobbyCallback callback = RegisterCallback(CommunicationState.Opened);

            _service.PublishMatchStateChange(LobbyCode, MatchStateVersion);

            Assert.That(() => callback.Received().OnMatchStateChanged(MatchStateVersion), Throws.Nothing);
        }

        [Test]
        public void PublishMatchStateChange_ClosedChannel_DisconnectsParticipant()
        {
            RegisterCallback(CommunicationState.Closed);

            _service.PublishMatchStateChange(LobbyCode, MatchStateVersion);

            Assert.That(() => _lobbyUseCase.Received().DisconnectLobbyParticipant(LobbyCode, AccountUserId),
                Throws.Nothing);
        }

        [Test]
        public void PublishMatchStateChange_LastParticipantDisconnected_ForgetsRoom()
        {
            RegisterCallback(CommunicationState.Closed);
            _lobbyUseCase.DisconnectLobbyParticipant(LobbyCode, AccountUserId)
                .Returns(LobbyActionOutcome.CreateDisbanded(CreateRoom()));

            _service.PublishMatchStateChange(LobbyCode, MatchStateVersion);

            Assert.That(_connectionRegistry.GetRoomCodes(), Is.Empty);
        }

        [Test]
        public void PublishMatchStateChange_UnnormalizedCode_LogsCanonicalCode()
        {
            RegisterCallback(CommunicationState.Closed);

            _service.PublishMatchStateChange(UnnormalizedLobbyCode, MatchStateVersion);

            Assert.That(() => _logger.Received().Warning(Arg.Any<string>(), AccountUserId, LobbyCode), Throws.Nothing);
        }

        [TestCaseSource(nameof(CallbackFailures))]
        public void PublishMatchStateChange_CallbackFails_RemovesCallback(Exception callbackFailure)
        {
            ILobbyCallback callback = RegisterCallback(CommunicationState.Opened);
            callback.When(client => client.OnMatchStateChanged(MatchStateVersion)).Do(_ => throw callbackFailure);

            _service.PublishMatchStateChange(LobbyCode, MatchStateVersion);

            Assert.That(_connectionRegistry.GetRoomCallbacks(LobbyCode), Is.Empty);
        }

        [Test]
        public void KickPlayerByUserId_RegisteredHostChannel_RequestsKick()
        {
            RegisterCallback(CommunicationState.Opened);

            _service.KickPlayerByUserId(LobbyCode, AccountUserId, TargetUserId);

            Assert.That(() => _lobbyUseCase.Received().KickPlayer(LobbyCode, AccountUserId, TargetUserId),
                Throws.Nothing);
        }

        [Test]
        public void KickPlayerByUserId_AcceptedKick_UnregistersOnlyTarget()
        {
            RegisterCallback(CommunicationState.Opened);
            _connectionRegistry.RegisterCallback(LobbyCode, TargetUserId,
                LobbyCallbackChannel.Create(CommunicationState.Opened));
            _lobbyUseCase.KickPlayer(LobbyCode, AccountUserId, TargetUserId)
                .Returns(LobbyActionOutcome.CreateSucceeded(CreateRoom()));

            _service.KickPlayerByUserId(LobbyCode, AccountUserId, TargetUserId);

            Assert.That(_connectionRegistry.GetRoomCallbacks(LobbyCode).Single().Key, Is.EqualTo(AccountUserId));
        }

        [Test]
        public void ExpireDisconnectedMatchParticipant_AcceptedDeparture_UnregistersCallback()
        {
            RegisterCallback(CommunicationState.Opened);
            _lobbyUseCase.LeaveLobby(LobbyCode, AccountUserId)
                .Returns(LobbyActionOutcome.CreateSucceeded(CreateRoom()));

            _service.ExpireDisconnectedMatchParticipant(LobbyCode, AccountUserId);

            Assert.That(_connectionRegistry.GetRoomCallbacks(LobbyCode), Is.Empty);
        }

        [Test]
        public void ExpireDisconnectedMatchParticipant_OpenedChannel_NotifiesExpiredParticipant()
        {
            ILobbyCallback callback = RegisterCallback(CommunicationState.Opened);
            _lobbyUseCase.LeaveLobby(LobbyCode, AccountUserId)
                .Returns(LobbyActionOutcome.CreateSucceeded(CreateRoom()));

            _service.ExpireDisconnectedMatchParticipant(LobbyCode, AccountUserId);

            Assert.That(() => callback.Received(1).OnPlayerLeftLobby(AccountUserId, ConnectionLostReason),
                Throws.Nothing);
        }

        [TestCaseSource(nameof(CallbackFailures))]
        public void ExpireDisconnectedMatchParticipant_NotificationFails_DoesNotThrow(Exception callbackFailure)
        {
            ILobbyCallback callback = RegisterCallback(CommunicationState.Opened);
            callback.When(client => client.OnPlayerLeftLobby(AccountUserId, ConnectionLostReason))
                .Do(_ => throw callbackFailure);
            _lobbyUseCase.LeaveLobby(LobbyCode, AccountUserId)
                .Returns(LobbyActionOutcome.CreateSucceeded(CreateRoom()));

            TestDelegate expireParticipant =
                () => _service.ExpireDisconnectedMatchParticipant(LobbyCode, AccountUserId);

            Assert.That(expireParticipant, Throws.Nothing);
        }

        [Test]
        public void StartGameFromLobby_HostNoLongerInRoom_ThrowsParticipantNotInLobby()
        {
            TestDelegate startAfterRemoval = () => _service.StartGameFromLobby(LobbyCode, AccountUserId);

            Assert.That(startAfterRemoval,
                Throws.TypeOf<FaultException>().With.Message.EqualTo(ParticipantNotInLobbyFault));
        }

        [Test]
        public void KickPlayerByUserId_HostRegisteredFromOtherSession_ThrowsLobbyHostRequired()
        {
            RegisterCallback(CommunicationState.Opened, OtherSessionId);

            TestDelegate kickFromOtherSession =
                () => _service.KickPlayerByUserId(LobbyCode, AccountUserId, TargetUserId);

            Assert.That(kickFromOtherSession,
                Throws.TypeOf<FaultException>().With.Message.EqualTo(LobbyHostRequiredFault));
        }

        [TestCase(ForgedLobbyCode, UnrecognizedLobbyCodeText)]
        [TestCase(LobbyCodeWithInnerLineBreak, UnrecognizedLobbyCodeText)]
        [TestCase(null, UnrecognizedLobbyCodeText)]
        [TestCase(UnnormalizedLobbyCode, LobbyCode)]
        public void GetPlayerMatch_ParticipantNotInRoom_LogsSafeCode(string receivedCode, string loggedCode)
        {
            ExceptionCapture.Capture<FaultException<MatchAccessFault>>(
                () => _service.GetPlayerMatch(receivedCode, AccountUserId));

            Assert.That(() => _logger.Received().Warning(Arg.Any<string>(), AccountUserId, loggedCode),
                Throws.Nothing);
        }

        [Test]
        public void SendLobbyChatMessage_StorageFailsWithForgedCode_LogsUnrecognizedCode()
        {
            var storageFailure = new InvalidOperationException();
            _accountAccessPolicy.ResolveAllowedAccountUserId(Arg.Any<string>()).Returns(_ => throw storageFailure);

            _service.SendLobbyChatMessage(new LobbyChatMessageSubmission { LobbyCode = ForgedLobbyCode });

            Assert.That(() => _logger.Received().Error(storageFailure, Arg.Any<string>(), UnrecognizedLobbyCodeText),
                Throws.Nothing);
        }

        [Test]
        public void SendLobbyChatMessage_InvalidArgumentsWithForgedCode_LogsUnrecognizedCode()
        {
            _accountAccessPolicy.ResolveAllowedAccountUserId(Arg.Any<string>())
                .Returns(_ => throw new ArgumentException());

            _service.SendLobbyChatMessage(new LobbyChatMessageSubmission { LobbyCode = ForgedLobbyCode });

            Assert.That(() => _logger.Received().Warning(Arg.Any<string>(), UnrecognizedLobbyCodeText),
                Throws.Nothing);
        }

        [Test]
        public void SendLobbyChatMessage_StorageFails_ReportsStorageUnavailable()
        {
            _accountAccessPolicy.ResolveAllowedAccountUserId(Arg.Any<string>())
                .Returns(_ => throw new InvalidOperationException());

            LobbyChatMessageSubmissionOutcome outcome = _service.SendLobbyChatMessage(
                new LobbyChatMessageSubmission { LobbyCode = ForgedLobbyCode });

            Assert.That(outcome.ChatMessageRejectionReason,
                Is.EqualTo(LobbyChatMessageRejectionReason.ChatStorageUnavailable));
        }

        [Test]
        public void SendLobbyChatMessage_InvalidArguments_ReportsInvalidMessage()
        {
            _accountAccessPolicy.ResolveAllowedAccountUserId(Arg.Any<string>())
                .Returns(_ => throw new ArgumentException());

            LobbyChatMessageSubmissionOutcome outcome = _service.SendLobbyChatMessage(
                new LobbyChatMessageSubmission { LobbyCode = ForgedLobbyCode });

            Assert.That(outcome.ChatMessageRejectionReason,
                Is.EqualTo(LobbyChatMessageRejectionReason.InvalidChatMessage));
        }

        [Test]
        public void StartGameFromLobby_StorageFails_ThrowsMatchUnavailable()
        {
            RegisterCallback(CommunicationState.Opened);
            _lobbyUseCase.StartMatchFromLobby(LobbyCode, AccountUserId)
                .Returns(_ => throw new InvalidOperationException());

            TestDelegate startWithoutStorage = () => _service.StartGameFromLobby(LobbyCode, AccountUserId);

            Assert.That(startWithoutStorage,
                Throws.TypeOf<FaultException>().With.Message.EqualTo(MatchUnavailableFault));
        }

        [Test]
        public void StartGameFromLobby_StorageFailsWithUnnormalizedCode_LogsCanonicalCode()
        {
            var storageFailure = new InvalidOperationException();
            RegisterCallback(CommunicationState.Opened);
            _lobbyUseCase.StartMatchFromLobby(UnnormalizedLobbyCode, AccountUserId)
                .Returns(_ => throw storageFailure);

            ExceptionCapture.Capture<FaultException>(
                () => _service.StartGameFromLobby(UnnormalizedLobbyCode, AccountUserId));

            Assert.That(() => _logger.Received().Error(storageFailure, Arg.Any<string>(), LobbyCode), Throws.Nothing);
        }

        private static LobbyRoomData CreateRoom()
        {
            return new LobbyRoomData(LobbyCode, new LobbyParticipantData { IdUser = AccountUserId },
                new LobbyConfiguration());
        }

        private ILobbyCallback RegisterCallback(CommunicationState channelState, string sessionId = null)
        {
            ILobbyCallback callback = LobbyCallbackChannel.Create(channelState, sessionId);
            _connectionRegistry.RegisterCallback(LobbyCode, AccountUserId, callback);

            return callback;
        }

        private void ConsumeSessionMessages(int messageCount)
        {
            for (int messageIndex = 0; messageIndex < messageCount; messageIndex++)
            {
                CaptureRadioFault();
            }
        }

        private FaultException<MatchAccessFault> CaptureRadioFault()
        {
            var submission = new RadioCommunicationSubmission
            {
                LobbyCode = LobbyCode,
                SelectedMarker = ContractRadioMarker.Highest
            };

            return ExceptionCapture.Capture<FaultException<MatchAccessFault>>(
                () => _service.SubmitRadioCommunication(submission, ForgedGuestUserId));
        }
    }
}
