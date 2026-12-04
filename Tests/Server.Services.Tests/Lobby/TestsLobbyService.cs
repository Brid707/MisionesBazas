using System;
using System.Collections.Generic;
using System.ServiceModel;
using System.ServiceModel.Channels;

using Application.Models;
using Application.Ports;
using NSubstitute;
using NUnit.Framework;
using Services.Contracts;
using Services.DataContracts;
using Services.Services;
using Server.Services.Tests.Support;
using TestSupport;
using TrickTakingMissions.Logging.Abstractions.Ports;
using Contract = global::Services.DataContracts;

namespace Server.Services.Tests.Lobby
{
    [TestFixture]
    public sealed class TestsLobbyService
    {
        private const string RoomCode = "LBY91";
        private const string HostSessionId = "sess-host";
        private const string PlayerTwoSessionId = "sess-p2";
        private const string OtherSessionId = "sess-other";
        private const string GuestSessionId = "sess-guest";
        private const string HostToken = "tok-host";
        private const string PlayerTwoToken = "tok-p2";
        private const string HostUsername = "HostPlayer";
        private const string PlayerTwoUsername = "SecondPlayer";
        private const string ValidChatText = "hello team";
        private const string BannedChatText = "prohibited";
        private const string FaultLobbyHostRequired = "LobbyHostRequired";
        private const string FaultMatchStartRejected = "MatchStartRejected";
        private const string FaultMatchUnavailable = "MatchUnavailable";
        private const string FaultParticipantNotAllowed = "ParticipantNotAllowed";
        private const string PlayerLeftReason = "Player left the lobby.";
        private const string PlayerKickedReason = "Player was kicked by the host.";
        private const string StorageErrorMessage = "Database unavailable";
        private const string ArgumentErrorMessage = "Invalid chat payload";

        private const int HostUserId = 7001;
        private const int PlayerTwoId = 7002;
        private const int PlayerThreeId = 7003;
        private const int PlayerFourId = 7004;
        private const int PlayerFiveId = 7005;
        private const int GuestUserId = -70099;
        private const int ZeroValue = 0;
        private const int SingleCount = 1;
        private const int StartedGameId = 88;
        private const int BanHours = 24;
        private const int CurrentPoints = 3;
        private const int AccumulatedPoints = 6;
        private const int PointThreshold = 6;
        private const byte TargetMissionCount = 3;
        private const byte PlayerLimitFour = 4;
        private const byte WaitingStatus = 1;
        private const byte InGameStatus = 2;
        private const long ReconnectStateVersion = 9L;
        private const long BroadcastStateVersion = 10L;

        private ILobbyUseCase _lobbyUseCase;
        private IMatchUseCase _matchUseCase;
        private ILobbyChatMessageUseCase _chatUseCase;
        private IAccountAccessPolicy _accessPolicy;
        private ILoggerService _logger;
        private LobbyService _service;

        [SetUp]
        public void SetUp()
        {
            _lobbyUseCase = Substitute.For<ILobbyUseCase>();
            _matchUseCase = Substitute.For<IMatchUseCase>();
            _lobbyUseCase.Match.Returns(_matchUseCase);
            _chatUseCase = Substitute.For<ILobbyChatMessageUseCase>();
            _chatUseCase.IsChatSendingAvailable.Returns(true);
            _accessPolicy = Substitute.For<IAccountAccessPolicy>();
            _accessPolicy.IsAccountOperationAllowed(Arg.Any<int>(), Arg.Any<string>()).Returns(true);
            _accessPolicy.ResolveAllowedAccountUserId(Arg.Any<string>()).Returns(HostUserId);
            _logger = Substitute.For<ILoggerService>();
            _service = new LobbyService(_lobbyUseCase, _chatUseCase, _accessPolicy, _logger);
        }

        [TearDown]
        public void TearDown()
        {
            LobbyCallbackRegistry.Shared.Rooms.TryRemove(RoomCode, out _);
            LobbyMatchPresence.ForgetRoom(RoomCode);
        }

        [Test]
        public void CreateLobby_RegisteredHost_ReturnsMappedLobbyWithChatAvailability()
        {
            IContextChannel hostChannel = CreateChannel(HostSessionId);
            _lobbyUseCase.CreateLobby(HostUserId, Arg.Any<LobbyConfiguration>()).Returns(new LobbyActionOutcome
            {
                IsSuccess = true,
                Lobby = CreateLobbyData(RoomCode, HostUserId, false)
            });

            LobbyResult result;
            using (CreateScope(hostChannel, HostToken))
            {
                result = _service.CreateLobby(HostUserId, new LobbySettings
                {
                    TargetMissionCount = TargetMissionCount,
                    PlayerLimit = PlayerLimitFour,
                    IsPrivate = false
                });
            }
            bool isMapped = result.IsSuccess &&
                result.Lobby.LobbyCode == RoomCode &&
                result.Lobby.IsChatSendingAvailable &&
                result.Lobby.Players.Count == SingleCount;

            Assert.That(isMapped, Is.True);
        }

        [Test]
        public void CreateLobby_UnauthenticatedRegisteredUser_ThrowsAuthenticationFault()
        {
            _accessPolicy.IsAccountOperationAllowed(HostUserId, Arg.Any<string>()).Returns(false);

            FaultException fault = ExceptionCapture.Capture<FaultException>(
                () => _service.CreateLobby(HostUserId, null));

            Assert.That(fault.Message, Is.EqualTo(ChatMessageRejectionReason.ChatAuthenticationRequired.ToString()));
        }

        [Test]
        public void CreateLobby_GuestHost_ReturnsIssuedGuestSessionToken()
        {
            IContextChannel guestChannel = CreateChannel(GuestSessionId);
            _lobbyUseCase.CreateLobby(GuestUserId, Arg.Any<LobbyConfiguration>()).Returns(new LobbyActionOutcome
            {
                IsSuccess = true,
                Lobby = CreateLobbyData(RoomCode, GuestUserId, false)
            });

            LobbyResult result;
            using (CreateScope(guestChannel, null))
            {
                result = _service.CreateLobby(GuestUserId, new LobbySettings { PlayerLimit = PlayerLimitFour });
            }

            Assert.That(result.GuestSessionToken, Is.Not.Null.And.Not.Empty);
        }

        [Test]
        public void JoinLobbyByCode_WaitingRoom_NotifiesExistingHostOfJoinedPlayer()
        {
            IContextChannel hostChannel = CreateChannel(HostSessionId);
            IContextChannel playerChannel = CreateChannel(PlayerTwoSessionId);
            int joinedUserId = ZeroValue;
            ((ILobbyCallback)hostChannel)
                .When(callback => callback.OnPlayerJoinedLobby(Arg.Any<LobbyPlayer>()))
                .Do(callInfo => joinedUserId = callInfo.Arg<LobbyPlayer>().IdUser);
            RegisterHostInRoom(hostChannel);
            _lobbyUseCase.JoinLobby(RoomCode, PlayerTwoId).Returns(new LobbyActionOutcome
            {
                IsSuccess = true,
                Lobby = CreateLobbyData(RoomCode, HostUserId, false),
                AffectedPlayer = new LobbyParticipantData { IdUser = PlayerTwoId, Username = PlayerTwoUsername }
            });

            using (CreateScope(playerChannel, PlayerTwoToken))
            {
                _service.JoinLobbyByCode(RoomCode, PlayerTwoId);
            }

            Assert.That(joinedUserId, Is.EqualTo(PlayerTwoId));
        }

        [Test]
        public void JoinLobbyByCode_InGameReconnection_BroadcastsMatchStateVersion()
        {
            IContextChannel hostChannel = CreateChannel(HostSessionId);
            IContextChannel playerChannel = CreateChannel(PlayerTwoSessionId);
            long broadcastVersion = ZeroValue;
            ((ILobbyCallback)hostChannel)
                .When(callback => callback.OnMatchStateChanged(Arg.Any<long>()))
                .Do(callInfo => broadcastVersion = callInfo.Arg<long>());
            RegisterHostInRoom(hostChannel);
            _lobbyUseCase.JoinLobby(RoomCode, PlayerTwoId).Returns(new LobbyActionOutcome
            {
                IsSuccess = true,
                Lobby = CreateLobbyData(RoomCode, HostUserId, true),
                AffectedPlayer = new LobbyParticipantData { IdUser = PlayerTwoId, Username = PlayerTwoUsername }
            });
            _matchUseCase.MarkParticipantReconnected(RoomCode, PlayerTwoId).Returns(new MatchReconnectionCommit
            {
                HasStateChanged = true,
                CommittedMatchStateVersion = ReconnectStateVersion
            });

            using (CreateScope(playerChannel, PlayerTwoToken))
            {
                _service.JoinLobbyByCode(RoomCode, PlayerTwoId);
            }

            Assert.That(broadcastVersion, Is.EqualTo(ReconnectStateVersion));
        }

        [Test]
        public void UpdateLobbySettings_RegisteredHost_PublishesUpdatedLobbyState()
        {
            IContextChannel hostChannel = CreateChannel(HostSessionId);
            int publishedCount = ZeroValue;
            ((ILobbyCallback)hostChannel)
                .When(callback => callback.OnLobbyStateChanged(Arg.Any<Contract.Lobby>()))
                .Do(_ => publishedCount++);
            RegisterHostInRoom(hostChannel);
            _lobbyUseCase.UpdateLobbySettings(RoomCode, HostUserId, Arg.Any<LobbyConfiguration>())
                .Returns(new LobbyActionOutcome
                {
                    IsSuccess = true,
                    Lobby = CreateLobbyData(RoomCode, HostUserId, false)
                });

            using (CreateScope(hostChannel, HostToken))
            {
                _service.UpdateLobbySettings(RoomCode, HostUserId, new LobbySettings { PlayerLimit = PlayerLimitFour });
            }

            Assert.That(publishedCount, Is.EqualTo(SingleCount));
        }

        [Test]
        public void UpdateLobbySettings_UnregisteredSession_ThrowsLobbyHostRequiredFault()
        {
            IContextChannel hostChannel = CreateChannel(HostSessionId);
            IContextChannel otherChannel = CreateChannel(OtherSessionId);
            RegisterHostInRoom(hostChannel);

            FaultException fault;
            using (CreateScope(otherChannel, HostToken))
            {
                fault = ExceptionCapture.Capture<FaultException>(
                    () => _service.UpdateLobbySettings(RoomCode, HostUserId, new LobbySettings()));
            }

            Assert.That(fault.Message, Is.EqualTo(FaultLobbyHostRequired));
        }

        [Test]
        public void KickPlayerByUserId_RegisteredHost_NotifiesRoomWithKickReason()
        {
            IContextChannel hostChannel = CreateChannel(HostSessionId);
            IContextChannel p2Channel = CreateChannel(PlayerTwoSessionId);
            string kickReason = null;
            ((ILobbyCallback)hostChannel)
                .When(callback => callback.OnPlayerLeftLobby(PlayerTwoId, Arg.Any<string>()))
                .Do(callInfo => kickReason = callInfo.ArgAt<string>(SingleCount));
            RegisterHostInRoom(hostChannel);
            RegisterPlayerInRoom(p2Channel, PlayerTwoId);
            _lobbyUseCase.KickPlayer(RoomCode, HostUserId, PlayerTwoId).Returns(new LobbyActionOutcome
            {
                IsSuccess = true,
                Lobby = CreateLobbyData(RoomCode, HostUserId, false)
            });

            using (CreateScope(hostChannel, HostToken))
            {
                _service.KickPlayerByUserId(RoomCode, HostUserId, PlayerTwoId);
            }

            Assert.That(kickReason, Is.EqualTo(PlayerKickedReason));
        }

        [Test]
        public void AuthorizeKickedPlayerReentry_RegisteredHost_ReturnsSuccessResult()
        {
            IContextChannel hostChannel = CreateChannel(HostSessionId);
            RegisterHostInRoom(hostChannel);
            _lobbyUseCase.AuthorizeKickedPlayerReentry(RoomCode, HostUserId, PlayerTwoId)
                .Returns(new LobbyActionOutcome
                {
                    IsSuccess = true,
                    Lobby = CreateLobbyData(RoomCode, HostUserId, false)
                });

            LobbyResult result;
            using (CreateScope(hostChannel, HostToken))
            {
                result = _service.AuthorizeKickedPlayerReentry(RoomCode, HostUserId, PlayerTwoId);
            }

            Assert.That(result.IsSuccess, Is.True);
        }

        [Test]
        public void SetPlayerReadyStatus_WhenSuccessful_NotifiesRoomOfReadinessChange()
        {
            IContextChannel hostChannel = CreateChannel(HostSessionId);
            bool? reportedReady = null;
            ((ILobbyCallback)hostChannel)
                .When(callback => callback.OnPlayerReadyStatusChanged(HostUserId, Arg.Any<bool>()))
                .Do(callInfo => reportedReady = callInfo.ArgAt<bool>(SingleCount));
            RegisterHostInRoom(hostChannel);
            _lobbyUseCase.UpdatePlayerReadiness(RoomCode, HostUserId, true).Returns(new LobbyActionOutcome
            {
                IsSuccess = true,
                Lobby = CreateLobbyData(RoomCode, HostUserId, false)
            });

            _service.SetPlayerReadyStatus(RoomCode, HostUserId, true);

            Assert.That(reportedReady, Is.True);
        }

        [Test]
        public void LeaveLobby_WaitingRoom_NotifiesRemainingHost()
        {
            IContextChannel hostChannel = CreateChannel(HostSessionId);
            IContextChannel p2Channel = CreateChannel(PlayerTwoSessionId);
            string leaveReason = null;
            ((ILobbyCallback)hostChannel)
                .When(callback => callback.OnPlayerLeftLobby(PlayerTwoId, Arg.Any<string>()))
                .Do(callInfo => leaveReason = callInfo.ArgAt<string>(SingleCount));
            RegisterHostInRoom(hostChannel);
            RegisterPlayerInRoom(p2Channel, PlayerTwoId);
            _lobbyUseCase.LeaveLobby(RoomCode, PlayerTwoId).Returns(new LobbyActionOutcome
            {
                IsSuccess = true,
                Lobby = CreateLobbyData(RoomCode, HostUserId, false)
            });

            _service.LeaveLobby(RoomCode, PlayerTwoId);

            Assert.That(leaveReason, Is.EqualTo(PlayerLeftReason));
        }

        [Test]
        public void LeaveLobby_InGameNotProcessed_FallsBackToPlayerLeftNotification()
        {
            IContextChannel hostChannel = CreateChannel(HostSessionId);
            IContextChannel p2Channel = CreateChannel(PlayerTwoSessionId);
            string leaveReason = null;
            ((ILobbyCallback)hostChannel)
                .When(callback => callback.OnPlayerLeftLobby(PlayerTwoId, Arg.Any<string>()))
                .Do(callInfo => leaveReason = callInfo.ArgAt<string>(SingleCount));
            RegisterHostInRoom(hostChannel);
            RegisterPlayerInRoom(p2Channel, PlayerTwoId);
            _lobbyUseCase.LeaveLobby(RoomCode, PlayerTwoId).Returns(new LobbyActionOutcome
            {
                IsSuccess = true,
                Lobby = CreateLobbyData(RoomCode, HostUserId, true)
            });
            _matchUseCase.LeaveMatch(RoomCode, PlayerTwoId).Returns(new MatchDepartureOutcome { IsProcessed = false });

            _service.LeaveLobby(RoomCode, PlayerTwoId);

            Assert.That(leaveReason, Is.EqualTo(PlayerLeftReason));
        }

        [Test]
        public void LeaveLobby_RoomDisbanded_RemovesCallbackRoom()
        {
            IContextChannel hostChannel = CreateChannel(HostSessionId);
            RegisterHostInRoom(hostChannel);
            _lobbyUseCase.LeaveLobby(RoomCode, HostUserId).Returns(new LobbyActionOutcome
            {
                IsSuccess = true,
                IsRoomDisbanded = true,
                Lobby = CreateLobbyData(RoomCode, HostUserId, false)
            });
            _matchUseCase.LeaveMatch(RoomCode, HostUserId).Returns(new MatchDepartureOutcome { IsProcessed = false });

            _service.LeaveLobby(RoomCode, HostUserId);

            Assert.That(LobbyCallbackRegistry.Shared.Rooms.ContainsKey(RoomCode), Is.False);
        }

        [Test]
        public void SendLobbyChatMessage_UnauthenticatedAccount_ReturnsAuthenticationRequired()
        {
            _accessPolicy.ResolveAllowedAccountUserId(Arg.Any<string>()).Returns(ZeroValue);

            LobbyChatMessageSubmissionOutcome outcome = _service.SendLobbyChatMessage(
                CreateChatSubmission(ValidChatText));

            Assert.That(outcome.ChatMessageRejectionReason,
                Is.EqualTo(LobbyChatMessageRejectionReason.ChatAuthenticationRequired));
        }

        [Test]
        public void SendLobbyChatMessage_NotInLobby_ReturnsParticipantNotInLobby()
        {
            _lobbyUseCase.GetParticipantUsername(RoomCode, HostUserId).Returns((string)null);

            LobbyChatMessageSubmissionOutcome outcome = _service.SendLobbyChatMessage(
                CreateChatSubmission(ValidChatText));

            Assert.That(outcome.ChatMessageRejectionReason,
                Is.EqualTo(LobbyChatMessageRejectionReason.ChatParticipantNotInLobby));
        }

        [Test]
        public void SendLobbyChatMessage_AcceptedMessage_BroadcastsPublishedMessageToRoom()
        {
            IContextChannel hostChannel = CreateChannel(HostSessionId);
            string publishedText = null;
            ((ILobbyCallback)hostChannel)
                .When(callback => callback.OnReceiveLobbyChatMessage(Arg.Any<LobbyMessage>()))
                .Do(callInfo => publishedText = callInfo.Arg<LobbyMessage>().Message);
            RegisterHostInRoom(hostChannel);
            _lobbyUseCase.GetParticipantUsername(RoomCode, HostUserId).Returns(HostUsername);
            _chatUseCase.ProcessChatMessage(Arg.Any<AuthenticatedChatMessageSubmission>())
                .Returns(new LobbyChatMessageProcessing
                {
                    ChatMessageRejectionReason = ChatMessageRejectionReason.None,
                    CanPublishChatMessage = true,
                    CensoredChatMessageText = ValidChatText
                });

            _service.SendLobbyChatMessage(CreateChatSubmission(ValidChatText));

            Assert.That(publishedText, Is.EqualTo(ValidChatText));
        }

        [Test]
        public void SendLobbyChatMessage_AccountBanned_RevokesSessionsAndNotifiesBan()
        {
            IContextChannel hostChannel = CreateChannel(HostSessionId);
            ChatAccountBanNotice deliveredNotice = null;
            ((ILobbyCallback)hostChannel)
                .When(callback => callback.OnChatAccountBanApplied(Arg.Any<ChatAccountBanNotice>()))
                .Do(callInfo => deliveredNotice = callInfo.Arg<ChatAccountBanNotice>());
            RegisterHostInRoom(hostChannel);
            _lobbyUseCase.GetParticipantUsername(RoomCode, HostUserId).Returns(HostUsername);
            _lobbyUseCase.LeaveLobby(RoomCode, HostUserId).Returns(new LobbyActionOutcome
            {
                IsSuccess = true,
                Lobby = CreateLobbyData(RoomCode, HostUserId, false)
            });
            _chatUseCase.ProcessChatMessage(Arg.Any<AuthenticatedChatMessageSubmission>())
                .Returns(CreateBannedChatProcessing());

            _service.SendLobbyChatMessage(CreateChatSubmission(BannedChatText));
            bool notifiedTemporaryBan = deliveredNotice != null &&
                deliveredNotice.ChatAccountBanType == ChatAccountBanType.Temporary;

            Assert.That(notifiedTemporaryBan, Is.True);
        }

        [Test]
        public void SendLobbyChatMessage_InvalidOperationException_ReturnsChatStorageUnavailable()
        {
            _lobbyUseCase.GetParticipantUsername(RoomCode, HostUserId).Returns(HostUsername);
            _chatUseCase.ProcessChatMessage(Arg.Any<AuthenticatedChatMessageSubmission>())
                .Returns(_ => throw new InvalidOperationException(StorageErrorMessage));

            LobbyChatMessageSubmissionOutcome outcome = _service.SendLobbyChatMessage(
                CreateChatSubmission(ValidChatText));

            Assert.That(outcome.ChatMessageRejectionReason,
                Is.EqualTo(LobbyChatMessageRejectionReason.ChatStorageUnavailable));
        }

        [Test]
        public void SendLobbyChatMessage_ArgumentException_ReturnsInvalidChatMessage()
        {
            _lobbyUseCase.GetParticipantUsername(RoomCode, HostUserId).Returns(HostUsername);
            _chatUseCase.ProcessChatMessage(Arg.Any<AuthenticatedChatMessageSubmission>())
                .Returns(_ => throw new ArgumentException(ArgumentErrorMessage));

            LobbyChatMessageSubmissionOutcome outcome = _service.SendLobbyChatMessage(
                CreateChatSubmission(ValidChatText));

            Assert.That(outcome.ChatMessageRejectionReason,
                Is.EqualTo(LobbyChatMessageRejectionReason.InvalidChatMessage));
        }

        [Test]
        public void StartGameFromLobby_StartedOutcome_BroadcastsGameStartingToRoom()
        {
            IContextChannel hostChannel = CreateChannel(HostSessionId);
            int startedGameId = ZeroValue;
            ((ILobbyCallback)hostChannel)
                .When(callback => callback.OnGameStarting(Arg.Any<int>()))
                .Do(callInfo => startedGameId = callInfo.Arg<int>());
            RegisterHostInRoom(hostChannel);
            _lobbyUseCase.StartMatchFromLobby(RoomCode, HostUserId).Returns(new LobbyMatchStartOutcome
            {
                IsStarted = true,
                GameId = StartedGameId
            });

            using (CreateScope(hostChannel, HostToken))
            {
                _service.StartGameFromLobby(RoomCode, HostUserId);
            }

            Assert.That(startedGameId, Is.EqualTo(StartedGameId));
        }

        [Test]
        public void StartGameFromLobby_RejectedOutcome_ThrowsMatchStartRejectedFault()
        {
            IContextChannel hostChannel = CreateChannel(HostSessionId);
            RegisterHostInRoom(hostChannel);
            _lobbyUseCase.StartMatchFromLobby(RoomCode, HostUserId)
                .Returns(new LobbyMatchStartOutcome { IsStarted = false });

            FaultException fault;
            using (CreateScope(hostChannel, HostToken))
            {
                fault = ExceptionCapture.Capture<FaultException>(
                    () => _service.StartGameFromLobby(RoomCode, HostUserId));
            }

            Assert.That(fault.Message, Is.EqualTo(FaultMatchStartRejected));
        }

        [Test]
        public void StartGameFromLobby_PersistenceFailure_ThrowsMatchUnavailableFault()
        {
            IContextChannel hostChannel = CreateChannel(HostSessionId);
            RegisterHostInRoom(hostChannel);
            _lobbyUseCase.StartMatchFromLobby(RoomCode, HostUserId)
                .Returns(_ => throw new InvalidOperationException(StorageErrorMessage));

            FaultException fault;
            using (CreateScope(hostChannel, HostToken))
            {
                fault = ExceptionCapture.Capture<FaultException>(
                    () => _service.StartGameFromLobby(RoomCode, HostUserId));
            }

            Assert.That(fault.Message, Is.EqualTo(FaultMatchUnavailable));
        }

        [Test]
        public void PublishMatchStateChange_ClosedParticipantChannel_DisconnectsParticipant()
        {
            IContextChannel hostChannel = CreateChannel(HostSessionId);
            IContextChannel p2Channel = CreateChannel(PlayerTwoSessionId);
            int disconnectedUserId = ZeroValue;
            _lobbyUseCase.DisconnectLobbyParticipant(RoomCode, Arg.Any<int>()).Returns(callInfo =>
            {
                disconnectedUserId = callInfo.ArgAt<int>(SingleCount);
                return new LobbyActionOutcome { IsSuccess = false };
            });
            RegisterHostInRoom(hostChannel);
            RegisterPlayerInRoom(p2Channel, PlayerTwoId);
            p2Channel.State.Returns(CommunicationState.Closed);

            _service.PublishMatchStateChange(RoomCode, BroadcastStateVersion);

            Assert.That(disconnectedUserId, Is.EqualTo(PlayerTwoId));
        }

        [Test]
        public void PublishMatchStateChange_TimeoutOnParticipantCallback_DisconnectsParticipant()
        {
            IContextChannel p3Channel = CreateChannel(PlayerTwoSessionId);
            int disconnectedUserId = ZeroValue;
            _lobbyUseCase.DisconnectLobbyParticipant(RoomCode, Arg.Any<int>()).Returns(callInfo =>
            {
                disconnectedUserId = callInfo.ArgAt<int>(SingleCount);
                return new LobbyActionOutcome { IsSuccess = false };
            });
            ((ILobbyCallback)p3Channel)
                .When(callback => callback.OnMatchStateChanged(Arg.Any<long>()))
                .Do(_ => throw new TimeoutException());
            RegisterPlayerInRoom(p3Channel, PlayerThreeId);

            _service.PublishMatchStateChange(RoomCode, BroadcastStateVersion);

            Assert.That(disconnectedUserId, Is.EqualTo(PlayerThreeId));
        }

        [Test]
        public void PublishMatchStateChange_CommunicationExceptionOnCallback_DisconnectsParticipant()
        {
            IContextChannel p4Channel = CreateChannel(PlayerTwoSessionId);
            int disconnectedUserId = ZeroValue;
            _lobbyUseCase.DisconnectLobbyParticipant(RoomCode, Arg.Any<int>()).Returns(callInfo =>
            {
                disconnectedUserId = callInfo.ArgAt<int>(SingleCount);
                return new LobbyActionOutcome { IsSuccess = false };
            });
            ((ILobbyCallback)p4Channel)
                .When(callback => callback.OnMatchStateChanged(Arg.Any<long>()))
                .Do(_ => throw new CommunicationException());
            RegisterPlayerInRoom(p4Channel, PlayerFourId);

            _service.PublishMatchStateChange(RoomCode, BroadcastStateVersion);

            Assert.That(disconnectedUserId, Is.EqualTo(PlayerFourId));
        }

        [Test]
        public void ChannelClosedEvent_RegisteredParticipant_DisconnectsParticipant()
        {
            IContextChannel p5Channel = CreateChannel(PlayerTwoSessionId);
            int disconnectedUserId = ZeroValue;
            _lobbyUseCase.DisconnectLobbyParticipant(RoomCode, Arg.Any<int>()).Returns(callInfo =>
            {
                disconnectedUserId = callInfo.ArgAt<int>(SingleCount);
                return new LobbyActionOutcome { IsSuccess = false };
            });
            RegisterPlayerInRoom(p5Channel, PlayerFiveId);

            p5Channel.Closed += Raise.Event();

            Assert.That(disconnectedUserId, Is.EqualTo(PlayerFiveId));
        }

        [Test]
        public void ExpireDisconnectedMatchParticipant_ValidParticipant_NotifiesRoomOfDeparture()
        {
            IContextChannel hostChannel = CreateChannel(HostSessionId);
            int departedUserId = ZeroValue;
            ((ILobbyCallback)hostChannel)
                .When(callback => callback.OnPlayerLeftLobby(Arg.Any<int>(), Arg.Any<string>()))
                .Do(callInfo => departedUserId = callInfo.ArgAt<int>(ZeroValue));
            RegisterHostInRoom(hostChannel);
            _lobbyUseCase.LeaveLobby(RoomCode, PlayerTwoId).Returns(new LobbyActionOutcome
            {
                IsSuccess = true,
                Lobby = CreateLobbyData(RoomCode, HostUserId, false)
            });

            _service.ExpireDisconnectedMatchParticipant(RoomCode, PlayerTwoId);

            Assert.That(departedUserId, Is.EqualTo(PlayerTwoId));
        }

        [Test]
        public void LeaveMatch_ReturnedToLobby_NotifiesMatchReturnedToLobby()
        {
            IContextChannel hostChannel = CreateChannel(HostSessionId);
            IContextChannel p2Channel = CreateChannel(PlayerTwoSessionId);
            int returnedDepartedId = ZeroValue;
            ((ILobbyCallback)hostChannel)
                .When(callback => callback.OnMatchReturnedToLobby(Arg.Any<Contract.Lobby>(), Arg.Any<int>()))
                .Do(callInfo => returnedDepartedId = callInfo.ArgAt<int>(SingleCount));
            RegisterHostInRoom(hostChannel);
            RegisterPlayerInRoom(p2Channel, PlayerTwoId);
            _lobbyUseCase.LeaveLobby(RoomCode, PlayerTwoId).Returns(new LobbyActionOutcome { IsSuccess = true });
            _lobbyUseCase.ReturnLobbyToWaitingState(RoomCode).Returns(new LobbyActionOutcome
            {
                IsSuccess = true,
                Lobby = CreateLobbyData(RoomCode, HostUserId, false)
            });
            _matchUseCase.LeaveMatch(RoomCode, PlayerTwoId).Returns(new MatchDepartureOutcome
            {
                IsProcessed = true,
                DepartedUserId = PlayerTwoId,
                ResolutionStatus = MatchDepartureResolutionStatus.ReturnedToLobby
            });

            using (CreateScope(p2Channel, PlayerTwoToken))
            {
                _service.LeaveMatch(RoomCode, PlayerTwoId);
            }

            Assert.That(returnedDepartedId, Is.EqualTo(PlayerTwoId));
        }

        [Test]
        public void GetPlayerMatch_UnregisteredParticipant_ThrowsParticipantNotAllowedFault()
        {
            FaultException<MatchAccessFault> fault = ExceptionCapture.Capture<FaultException<MatchAccessFault>>(
                () => _service.GetPlayerMatch(RoomCode, HostUserId));

            Assert.That(fault.Detail.FailureCode, Is.EqualTo(FaultParticipantNotAllowed));
        }

        [Test]
        public void PlayCard_UnregisteredParticipant_ThrowsParticipantNotAllowedFault()
        {
            Contract.CardPlaySubmission submission = new Contract.CardPlaySubmission { LobbyCode = RoomCode };

            FaultException<MatchAccessFault> fault = ExceptionCapture.Capture<FaultException<MatchAccessFault>>(
                () => _service.PlayCard(submission, HostUserId));

            Assert.That(fault.Detail.FailureCode, Is.EqualTo(FaultParticipantNotAllowed));
        }

        [Test]
        public void SubmitDistressSignal_UnregisteredParticipant_ThrowsParticipantNotAllowedFault()
        {
            DistressSignalSubmission submission = new DistressSignalSubmission
            {
                LobbyCode = RoomCode,
                MatchId = Guid.NewGuid(),
                MissionAttemptId = SingleCount,
                ActionType = Contract.DistressSignalActionType.ProposeUsage
            };

            FaultException<MatchAccessFault> fault = ExceptionCapture.Capture<FaultException<MatchAccessFault>>(
                () => _service.SubmitDistressSignal(submission, HostUserId));

            Assert.That(fault.Detail.FailureCode, Is.EqualTo(FaultParticipantNotAllowed));
        }

        [Test]
        public void SubmitRadioCommunication_UnregisteredParticipant_ThrowsParticipantNotAllowedFault()
        {
            RadioCommunicationSubmission submission = new RadioCommunicationSubmission { LobbyCode = RoomCode };

            FaultException<MatchAccessFault> fault = ExceptionCapture.Capture<FaultException<MatchAccessFault>>(
                () => _service.SubmitRadioCommunication(submission, HostUserId));

            Assert.That(fault.Detail.FailureCode, Is.EqualTo(FaultParticipantNotAllowed));
        }

        [Test]
        public void SpecialPreparationAndDraftDelegation_UnregisteredParticipant_ThrowsMatchAccessFault()
        {
            bool allRejected =
                IsMatchAccessFault(() => _service.IdentifyHeartNineOwner(
                    new HeartNineIdentificationSubmission { LobbyCode = RoomCode }, HostUserId)) &&
                IsMatchAccessFault(() => _service.AssignMissionTrickDistribution(
                    new MissionTrickDistributionSubmission { LobbyCode = RoomCode }, HostUserId)) &&
                IsMatchAccessFault(() => _service.AssignMissionRole(
                    new MissionRoleAssignmentSubmission { LobbyCode = RoomCode }, HostUserId)) &&
                IsMatchAccessFault(() => _service.RespondToBlindObjectives(
                    new BlindObjectiveResponseSubmission
                    {
                        LobbyCode = RoomCode,
                        Response = Contract.BlindObjectiveResponse.Yes
                    }, HostUserId)) &&
                IsMatchAccessFault(() => _service.ProcessObjectiveDraftAction(
                    new MissionObjectiveDraftSubmission { LobbyCode = RoomCode }, HostUserId)) &&
                IsMatchAccessFault(() => _service.ConfirmMissionRetry(
                    new MissionRetrySubmission { LobbyCode = RoomCode }, HostUserId)) &&
                IsMatchAccessFault(() => _service.SubmitDepartureResolutionVote(
                    new DepartureResolutionVoteSubmission
                    {
                        LobbyCode = RoomCode,
                        SelectedOption = MatchDepartureVoteOption.ReturnToLobby
                    }, HostUserId));

            Assert.That(allRejected, Is.True);
        }

        private static bool IsMatchAccessFault(Action action)
        {
            return ExceptionCapture.Capture<FaultException<MatchAccessFault>>(action) != null;
        }

        private void RegisterHostInRoom(IContextChannel hostChannel)
        {
            _lobbyUseCase.CreateLobby(HostUserId, Arg.Any<LobbyConfiguration>()).Returns(new LobbyActionOutcome
            {
                IsSuccess = true,
                Lobby = CreateLobbyData(RoomCode, HostUserId, false)
            });
            using (CreateScope(hostChannel, HostToken))
            {
                _service.CreateLobby(HostUserId, new LobbySettings());
            }
        }

        private void RegisterPlayerInRoom(IContextChannel channel, int userId)
        {
            _lobbyUseCase.JoinLobby(RoomCode, userId).Returns(new LobbyActionOutcome
            {
                IsSuccess = true,
                Lobby = CreateLobbyData(RoomCode, HostUserId, false),
                AffectedPlayer = new LobbyParticipantData { IdUser = userId, Username = PlayerTwoUsername }
            });
            using (CreateScope(channel, PlayerTwoToken))
            {
                _service.JoinLobbyByCode(RoomCode, userId);
            }
        }

        private static LobbyChatMessageSubmission CreateChatSubmission(string text)
        {
            return new LobbyChatMessageSubmission
            {
                LobbyCode = RoomCode,
                ChatMessageSubmissionId = Guid.NewGuid(),
                OriginalChatMessageText = text
            };
        }

        private static LobbyChatMessageProcessing CreateBannedChatProcessing()
        {
            return new LobbyChatMessageProcessing
            {
                ChatMessageRejectionReason = ChatMessageRejectionReason.ChatAccountBanned,
                RecordedChatInfraction = new ChatInfractionRecord
                {
                    IsAccountBanned = true,
                    IsPermanentBan = false,
                    CurrentMessageInfractionPoints = CurrentPoints,
                    AccumulatedChatInfractionPoints = AccumulatedPoints,
                    ChatInfractionPointThreshold = PointThreshold,
                    RemainingChatInfractionPointsBeforeBan = ZeroValue,
                    ThreateningChatMessageCount = SingleCount,
                    EvaluatedAtUtc = DateTime.UtcNow,
                    ChatAccountBanEndsAtUtc = DateTime.UtcNow.AddHours(BanHours)
                }
            };
        }

        private static IContextChannel CreateChannel(string sessionId)
        {
            IContextChannel channel = Substitute.For<IContextChannel, ILobbyCallback>();
            channel.State.Returns(CommunicationState.Opened);
            channel.SessionId.Returns(sessionId);

            return channel;
        }

        private static OperationContextScope CreateScope(IContextChannel channel, string accountSessionToken)
        {
            return TestOperationContextScope.Create(channel, channel.SessionId, accountSessionToken);
        }

        private static LobbyRoomData CreateLobbyData(string code, int hostUserId, bool isInGame)
        {
            return new LobbyRoomData
            {
                LobbyCode = code,
                HostUserId = hostUserId,
                TargetMissionCount = TargetMissionCount,
                PlayerLimit = PlayerLimitFour,
                Status = isInGame ? InGameStatus : WaitingStatus,
                IsInGame = isInGame,
                IsPrivate = false,
                StateVersion = SingleCount,
                Players = new List<LobbyParticipantData>
                {
                    new LobbyParticipantData
                    {
                        IdUser = hostUserId,
                        Username = HostUsername,
                        IsHost = true,
                        IsReady = true
                    }
                }
            };
        }
    }
}
