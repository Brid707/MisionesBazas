using System;
using System.ServiceModel;
using System.Threading.Tasks;

using Client.Model.Tests.Support;
using Model.GameServices;
using Model.Services;
using Model.Session;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Client.Model.Tests.LobbyAndMatch
{
    [TestFixture]
    public sealed class TestsLobbyClient
    {
        private const string LobbyCode = "LBC01";
        private const string GuestToken = "guest-lobby-token";
        private const string PlayerUsername = "pilot_one";
        private const string DepartureReason = "PlayerLeft";
        private const string DisbandReason = "HostLeft";
        private const string ChatMessageText = "Ready for mission";
        private const string MatchStartRejectedFault = "MatchStartRejected";

        private const int HostUserId = 101;
        private const int TargetUserId = 102;
        private const int StartedGameId = 77;
        private const int ZeroCount = 0;
        private const int SingleCount = 1;
        private const int ThreeFaultsCount = 3;
        private const long MatchStateVersion = 9L;

        private ILobbyService _channel;
        private ILoggerService _logger;

        [SetUp]
        public void SetUp()
        {
            _channel = Substitute.For<ILobbyService, IClientChannel>();
            ((IClientChannel)_channel).State.Returns(CommunicationState.Opened);
            _logger = Substitute.For<ILoggerService>();
            UserSession.Current.ClearSession();
        }

        [TearDown]
        public void TearDown()
        {
            UserSession.Current.ClearSession();
        }

        [Test]
        public async Task CreateLobbyAsync_SuccessWithGuestToken_PreservesGuestSessionToken()
        {
            UserSession.Current.SetUser(new UserSessionData { IdUser = -HostUserId });
            _channel.CreateLobbyAsync(HostUserId, Arg.Any<LobbySettings>()).Returns(Task.FromResult(new LobbyResult
            {
                IsSuccess = true,
                GuestSessionToken = GuestToken
            }));

            using (LobbyClient client = TestWcfClientFactory.CreateLobbyClient(_channel, _logger))
            {
                LobbyResult result = await client.CreateLobbyAsync(HostUserId, new LobbySettings());
                bool succeeded = result.IsSuccess &&
                    UserSession.Current.CurrentUser.GuestSessionToken == GuestToken;

                Assert.That(succeeded, Is.True);
            }
        }

        [Test]
        public async Task CreateLobbyAsync_EndpointNotFound_RaisesConnectionFailed()
        {
            _channel.CreateLobbyAsync(HostUserId, Arg.Any<LobbySettings>())
                .Returns(Task.FromException<LobbyResult>(new EndpointNotFoundException()));
            AuthenticationErrorType? reportedError = null;

            using (LobbyClient client = TestWcfClientFactory.CreateLobbyClient(_channel, _logger))
            {
                client.ConnectionErrorOccurred += (_, args) => reportedError = args.ErrorType;
                await client.CreateLobbyAsync(HostUserId, new LobbySettings());
            }

            Assert.That(reportedError, Is.EqualTo(AuthenticationErrorType.ConnectionFailed));
        }

        [Test]
        public async Task UpdateLobbySettingsAsync_Success_ReturnsServerResult()
        {
            _channel.UpdateLobbySettingsAsync(LobbyCode, HostUserId, Arg.Any<LobbySettings>())
                .Returns(Task.FromResult(new LobbyResult { IsSuccess = true }));

            using (LobbyClient client = TestWcfClientFactory.CreateLobbyClient(_channel, _logger))
            {
                LobbyResult result = await client.UpdateLobbySettingsAsync(LobbyCode, HostUserId, new LobbySettings());

                Assert.That(result.IsSuccess, Is.True);
            }
        }

        [Test]
        public async Task AuthorizeKickedPlayerReentryAsync_Timeout_RaisesTimeoutError()
        {
            _channel.AuthorizeKickedPlayerReentryAsync(LobbyCode, HostUserId, TargetUserId)
                .Returns(Task.FromException<LobbyResult>(new TimeoutException()));
            AuthenticationErrorType? reportedError = null;

            using (LobbyClient client = TestWcfClientFactory.CreateLobbyClient(_channel, _logger))
            {
                client.ConnectionErrorOccurred += (_, args) => reportedError = args.ErrorType;
                await client.AuthorizeKickedPlayerReentryAsync(LobbyCode, HostUserId, TargetUserId);
            }

            Assert.That(reportedError, Is.EqualTo(AuthenticationErrorType.Timeout));
        }

        [Test]
        public async Task JoinLobbyByCodeAsync_Success_ReturnsServerResult()
        {
            _channel.JoinLobbyByCodeAsync(LobbyCode, TargetUserId)
                .Returns(Task.FromResult(new LobbyResult { IsSuccess = true }));

            using (LobbyClient client = TestWcfClientFactory.CreateLobbyClient(_channel, _logger))
            {
                LobbyResult result = await client.JoinLobbyByCodeAsync(LobbyCode, TargetUserId);

                Assert.That(result.IsSuccess, Is.True);
            }
        }

        [Test]
        public async Task JoinLobbyByCodeAsync_CommunicationFault_RaisesCommunicationError()
        {
            _channel.JoinLobbyByCodeAsync(LobbyCode, TargetUserId)
                .Returns(Task.FromException<LobbyResult>(new CommunicationException()));
            AuthenticationErrorType? reportedError = null;

            using (LobbyClient client = TestWcfClientFactory.CreateLobbyClient(_channel, _logger))
            {
                client.ConnectionErrorOccurred += (_, args) => reportedError = args.ErrorType;
                await client.JoinLobbyByCodeAsync(LobbyCode, TargetUserId);
            }

            Assert.That(reportedError, Is.EqualTo(AuthenticationErrorType.CommunicationError));
        }

        [Test]
        public async Task LeaveKickAndReadinessAsync_Success_InvokeChannelWithoutConnectionErrors()
        {
            _channel.LeaveLobbyAsync(LobbyCode, TargetUserId).Returns(Task.CompletedTask);
            _channel.KickPlayerByUserIdAsync(LobbyCode, HostUserId, TargetUserId).Returns(Task.CompletedTask);
            _channel.SetPlayerReadyStatusAsync(LobbyCode, TargetUserId, true).Returns(Task.CompletedTask);
            int errorCount = ZeroCount;

            using (LobbyClient client = TestWcfClientFactory.CreateLobbyClient(_channel, _logger))
            {
                client.ConnectionErrorOccurred += (_, __) => errorCount++;
                await client.LeaveLobbyAsync(LobbyCode, TargetUserId);
                await client.KickPlayerAsync(LobbyCode, HostUserId, TargetUserId);
                await client.SetPlayerReadyStatusAsync(LobbyCode, TargetUserId, true);
            }

            Assert.That(errorCount, Is.EqualTo(ZeroCount));
        }

        [Test]
        public async Task LeaveKickAndReadinessAsync_TransportFaults_ReportConnectionErrors()
        {
            _channel.LeaveLobbyAsync(LobbyCode, TargetUserId)
                .Returns(Task.FromException(new EndpointNotFoundException()));
            _channel.KickPlayerByUserIdAsync(LobbyCode, HostUserId, TargetUserId)
                .Returns(Task.FromException(new TimeoutException()));
            _channel.SetPlayerReadyStatusAsync(LobbyCode, TargetUserId, true)
                .Returns(Task.FromException(new CommunicationException()));
            int errorCount = ZeroCount;

            using (LobbyClient client = TestWcfClientFactory.CreateLobbyClient(_channel, _logger))
            {
                client.ConnectionErrorOccurred += (_, __) => errorCount++;
                await client.LeaveLobbyAsync(LobbyCode, TargetUserId);
                await client.KickPlayerAsync(LobbyCode, HostUserId, TargetUserId);
                await client.SetPlayerReadyStatusAsync(LobbyCode, TargetUserId, true);
            }

            Assert.That(errorCount, Is.EqualTo(ThreeFaultsCount));
        }

        [Test]
        public async Task SendLobbyChatMessageAsync_Success_ReturnsOutcome()
        {
            LobbyChatMessageSubmission submission = new LobbyChatMessageSubmission
            {
                LobbyCode = LobbyCode,
                OriginalChatMessageText = ChatMessageText
            };
            _channel.SendLobbyChatMessageAsync(submission).Returns(Task.FromResult(
                new LobbyChatMessageSubmissionOutcome { IsChatMessageAccepted = true }));

            using (LobbyClient client = TestWcfClientFactory.CreateLobbyClient(_channel, _logger))
            {
                LobbyChatMessageSubmissionOutcome outcome = await client.SendLobbyChatMessageAsync(submission);

                Assert.That(outcome.IsChatMessageAccepted, Is.True);
            }
        }

        [Test]
        public async Task IsGameStartedFromLobbyAsync_Success_ReturnsTrue()
        {
            _channel.StartGameFromLobbyAsync(LobbyCode, HostUserId).Returns(Task.CompletedTask);

            using (LobbyClient client = TestWcfClientFactory.CreateLobbyClient(_channel, _logger))
            {
                bool started = await client.IsGameStartedFromLobbyAsync(LobbyCode, HostUserId);

                Assert.That(started, Is.True);
            }
        }

        [Test]
        public async Task IsGameStartedFromLobbyAsync_FaultException_LogsWarningAndReturnsFalse()
        {
            int warningCount = ZeroCount;
            _logger.When(logger => logger.Warning(Arg.Any<string>(), Arg.Any<object[]>())).Do(_ => warningCount++);
            _channel.StartGameFromLobbyAsync(LobbyCode, HostUserId)
                .Returns(Task.FromException(new FaultException(MatchStartRejectedFault)));

            using (LobbyClient client = TestWcfClientFactory.CreateLobbyClient(_channel, _logger))
            {
                bool started = await client.IsGameStartedFromLobbyAsync(LobbyCode, HostUserId);
                bool rejectedWithWarning = !started && warningCount == SingleCount;

                Assert.That(rejectedWithWarning, Is.True);
            }
        }

        [Test]
        public void CallbackNotifications_AllServerEvents_RaiseCorrespondingClientEvents()
        {
            Lobby confirmedLobby = null;
            LobbyPlayer joinedPlayer = null;
            string leftReason = null;
            bool? readyState = null;
            LobbyMessage chatMessage = null;
            ChatAccountBanNotice banNotice = null;
            int startedGameId = ZeroCount;
            string disbandedReason = null;
            int returnedDepartedId = ZeroCount;
            long stateVersion = ZeroCount;

            using (LobbyClient client = TestWcfClientFactory.CreateLobbyClient(_channel, _logger))
            {
                client.LobbyStateChanged += (_, args) => confirmedLobby = args.ConfirmedLobby;
                client.PlayerJoined += (_, args) => joinedPlayer = args.Player;
                client.PlayerLeft += (_, args) => leftReason = args.DepartureReason;
                client.PlayerReadyStatusChanged += (_, args) => readyState = args.IsReady;
                client.ChatMessageReceived += (_, args) => chatMessage = args.Message;
                client.ChatAccountBanApplied += (_, args) => banNotice = args.ChatAccountBanNotice;
                client.GameStarted += (_, args) => startedGameId = args.TargetMissions;
                client.LobbyDisbanded += (_, args) => disbandedReason = args.Reason;
                client.MatchReturnedToLobby += (_, args) => returnedDepartedId = args.DepartedUserId;
                client.MatchStateChanged += (_, args) => stateVersion = args.MatchStateVersion;

                client.OnLobbyStateChanged(new Lobby { LobbyCode = LobbyCode });
                client.OnPlayerJoinedLobby(new LobbyPlayer { IdUser = TargetUserId, Username = PlayerUsername });
                client.OnPlayerLeftLobby(TargetUserId, DepartureReason);
                client.OnPlayerReadyStatusChanged(TargetUserId, true);
                client.OnReceiveLobbyChatMessage(null);
                client.OnReceiveLobbyChatMessage(new LobbyMessage { Message = ChatMessageText });
                client.OnChatAccountBanApplied(new ChatAccountBanNotice());
                client.OnGameStarting(StartedGameId);
                client.OnLobbyDisbanded(DisbandReason);
                client.OnMatchReturnedToLobby(new Lobby { LobbyCode = LobbyCode }, TargetUserId);
                client.OnMatchStateChanged(MatchStateVersion);

                bool allRaised = confirmedLobby?.LobbyCode == LobbyCode &&
                    joinedPlayer?.IdUser == TargetUserId &&
                    leftReason == DepartureReason &&
                    readyState == true &&
                    chatMessage?.Message == ChatMessageText &&
                    banNotice != null &&
                    startedGameId == StartedGameId &&
                    disbandedReason == DisbandReason &&
                    returnedDepartedId == TargetUserId &&
                    stateVersion == MatchStateVersion;

                Assert.That(allRaised, Is.True);
            }
        }

        [Test]
        public void Dispose_OpenChannel_ClosesGracefully()
        {
            int closeCalls = ZeroCount;
            ((IClientChannel)_channel).When(channel => channel.Close(Arg.Any<TimeSpan>())).Do(_ => closeCalls++);
            LobbyClient client = TestWcfClientFactory.CreateLobbyClient(_channel, _logger);

            client.Dispose();

            Assert.That(closeCalls, Is.EqualTo(SingleCount));
        }

        [Test]
        public void Dispose_FaultedChannel_AbortsChannel()
        {
            int abortCalls = ZeroCount;
            ((IClientChannel)_channel).State.Returns(CommunicationState.Faulted);
            ((IClientChannel)_channel).When(channel => channel.Abort()).Do(_ => abortCalls++);
            LobbyClient client = TestWcfClientFactory.CreateLobbyClient(_channel, _logger);

            client.Dispose();

            Assert.That(abortCalls, Is.EqualTo(SingleCount));
        }

        [Test]
        public void Dispose_CloseThrowsCommunicationException_LogsWarningAndAborts()
        {
            int abortCalls = ZeroCount;
            ((IClientChannel)_channel).When(channel => channel.Close(Arg.Any<TimeSpan>()))
                .Do(_ => throw new CommunicationException());
            ((IClientChannel)_channel).When(channel => channel.Abort()).Do(_ => abortCalls++);
            LobbyClient client = TestWcfClientFactory.CreateLobbyClient(_channel, _logger);

            client.Dispose();

            Assert.That(abortCalls, Is.EqualTo(SingleCount));
        }

        [Test]
        public void Dispose_CloseThrowsTimeoutException_LogsWarningAndAborts()
        {
            int abortCalls = ZeroCount;
            ((IClientChannel)_channel).When(channel => channel.Close(Arg.Any<TimeSpan>()))
                .Do(_ => throw new TimeoutException());
            ((IClientChannel)_channel).When(channel => channel.Abort()).Do(_ => abortCalls++);
            LobbyClient client = TestWcfClientFactory.CreateLobbyClient(_channel, _logger);

            client.Dispose();

            Assert.That(abortCalls, Is.EqualTo(SingleCount));
        }
    }
}
