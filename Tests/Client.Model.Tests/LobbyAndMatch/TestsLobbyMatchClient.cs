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
    public sealed class TestsLobbyMatchClient
    {
        private const string LobbyCode = "MCH01";
        private const string GuestToken = "guest-match-token";
        private const string FaultParticipantNotAllowed = "ParticipantNotAllowed";
        private const string GenericFaultMessage = "Unexpected server fault";
        private const string CommunicationFailureMessage = "Socket reset";
        private const string TimeoutFailureMessage = "Request timed out";

        private const int ParticipantUserId = 101;
        private const int AttemptId = 2;
        private const int ZeroCount = 0;
        private const int SingleCount = 1;
        private const byte LobbyStatusWaiting = 1;
        private const byte LobbyStatusInGame = 2;
        private const long MatchStateVersion = 14L;

        private ILobbyService _channel;
        private LobbyServiceClient _proxy;
        private ILoggerService _logger;

        [SetUp]
        public void SetUp()
        {
            _channel = Substitute.For<ILobbyService, IClientChannel>();
            ((IClientChannel)_channel).State.Returns(CommunicationState.Opened);
            ILobbyServiceCallback callback = Substitute.For<ILobbyServiceCallback>();
            _proxy = TestWcfClientFactory.CreateOpenProxy<LobbyServiceClient, ILobbyService>(_channel, callback);
            _logger = Substitute.For<ILoggerService>();
            _channel.JoinLobbyByCode(LobbyCode, ParticipantUserId).Returns(new LobbyResult
            {
                IsSuccess = true,
                GuestSessionToken = GuestToken,
                Lobby = new Lobby { LobbyCode = LobbyCode, Status = LobbyStatusInGame }
            });
            UserSession.Current.ClearSession();
        }

        [TearDown]
        public void TearDown()
        {
            UserSession.Current.ClearSession();
        }

        [Test]
        public void NotifyMatchStateChanged_SubscriberAttached_RaisesEventWithVersion()
        {
            long receivedVersion = ZeroCount;
            using (LobbyMatchClient client = CreateClient())
            {
                client.MatchStateChanged += (_, args) => receivedVersion = args.MatchStateVersion;

                client.NotifyMatchStateChanged(MatchStateVersion);

                Assert.That(receivedVersion, Is.EqualTo(MatchStateVersion));
            }
        }

        [Test]
        public async Task GetPlayerMatchAsync_InGameLobby_TracksConnectedParticipantAndPreservesGuestToken()
        {
            Guid matchId = Guid.NewGuid();
            UserSession.Current.SetUser(new UserSessionData { IdUser = -ParticipantUserId });
            _channel.GetPlayerMatch(LobbyCode, ParticipantUserId).Returns(CreateSnapshot(matchId));

            using (LobbyMatchClient client = CreateClient())
            {
                await client.GetPlayerMatchAsync(LobbyCode, ParticipantUserId);
                bool isTracked = client.IsMatchParticipantConnected(matchId, AttemptId) &&
                    UserSession.Current.CurrentUser.GuestSessionToken == GuestToken;

                Assert.That(isTracked, Is.True);
            }
        }

        [Test]
        public async Task ResetObservedMatch_AfterGetPlayerMatch_MarksParticipantDisconnected()
        {
            Guid matchId = Guid.NewGuid();
            _channel.GetPlayerMatch(LobbyCode, ParticipantUserId).Returns(CreateSnapshot(matchId));

            using (LobbyMatchClient client = CreateClient())
            {
                await client.GetPlayerMatchAsync(LobbyCode, ParticipantUserId);
                client.ResetObservedMatch();

                Assert.That(client.IsMatchParticipantConnected(matchId, AttemptId), Is.False);
            }
        }

        [Test]
        public async Task LeaveMatchAsync_ValidMatch_ResetsObservedMatchState()
        {
            Guid matchId = Guid.NewGuid();
            _channel.GetPlayerMatch(LobbyCode, ParticipantUserId).Returns(CreateSnapshot(matchId));
            _channel.LeaveMatch(LobbyCode, ParticipantUserId).Returns(new LeaveMatchConfirmation
            {
                IsProcessed = true
            });

            using (LobbyMatchClient client = CreateClient())
            {
                await client.GetPlayerMatchAsync(LobbyCode, ParticipantUserId);
                LeaveMatchConfirmation result = await client.LeaveMatchAsync(LobbyCode, ParticipantUserId);
                bool leftAndReset = result.IsProcessed && !client.IsMatchParticipantConnected(matchId, AttemptId);

                Assert.That(leftAndReset, Is.True);
            }
        }

        [Test]
        public async Task AllMatchOperations_ValidChannel_DelegateToWcfProxy()
        {
            _channel.IdentifyHeartNineOwner(Arg.Any<HeartNineIdentificationSubmission>(), ParticipantUserId)
                .Returns(new MissionPreparationConfirmation());
            _channel.AssignMissionTrickDistribution(Arg.Any<MissionTrickDistributionSubmission>(), ParticipantUserId)
                .Returns(new MissionPreparationConfirmation());
            _channel.AssignMissionRole(Arg.Any<MissionRoleAssignmentSubmission>(), ParticipantUserId)
                .Returns(new MissionPreparationConfirmation());
            _channel.RespondToBlindObjectives(Arg.Any<BlindObjectiveResponseSubmission>(), ParticipantUserId)
                .Returns(new MissionPreparationConfirmation());
            _channel.SubmitRadioCommunication(Arg.Any<RadioCommunicationSubmission>(), ParticipantUserId)
                .Returns(new RadioCommunicationConfirmation());
            _channel.PlayCard(Arg.Any<CardPlaySubmission>(), ParticipantUserId)
                .Returns(new CardPlayDecision { IsAccepted = true });
            _channel.ProcessObjectiveDraftAction(Arg.Any<MissionObjectiveDraftSubmission>(), ParticipantUserId)
                .Returns(new MissionObjectiveDraftDecision());
            _channel.ConfirmMissionRetry(Arg.Any<MissionRetrySubmission>(), ParticipantUserId)
                .Returns(new MissionRetryDecision());
            _channel.SubmitDistressSignal(Arg.Any<DistressSignalSubmission>(), ParticipantUserId)
                .Returns(new DistressSignalConfirmation());
            _channel.SubmitDepartureResolutionVote(Arg.Any<DepartureResolutionVoteSubmission>(), ParticipantUserId)
                .Returns(new DepartureResolutionConfirmation());

            using (LobbyMatchClient client = CreateClient())
            {
                MissionPreparationConfirmation c1 = await client.IdentifyHeartNineOwnerAsync(
                    new HeartNineIdentificationSubmission { LobbyCode = LobbyCode }, ParticipantUserId);
                MissionPreparationConfirmation c2 = await client.AssignMissionTrickDistributionAsync(
                    new MissionTrickDistributionSubmission { LobbyCode = LobbyCode }, ParticipantUserId);
                MissionPreparationConfirmation c3 = await client.AssignMissionRoleAsync(
                    new MissionRoleAssignmentSubmission { LobbyCode = LobbyCode }, ParticipantUserId);
                MissionPreparationConfirmation c4 = await client.RespondToBlindObjectivesAsync(
                    new BlindObjectiveResponseSubmission { LobbyCode = LobbyCode }, ParticipantUserId);
                RadioCommunicationConfirmation c5 = await client.SubmitRadioCommunicationAsync(
                    new RadioCommunicationSubmission { LobbyCode = LobbyCode }, ParticipantUserId);
                CardPlayDecision c6 = await client.PlayCardAsync(
                    new CardPlaySubmission { LobbyCode = LobbyCode }, ParticipantUserId);
                MissionObjectiveDraftDecision c7 = await client.ProcessObjectiveDraftActionAsync(
                    new MissionObjectiveDraftSubmission { LobbyCode = LobbyCode }, ParticipantUserId);
                MissionRetryDecision c8 = await client.ConfirmMissionRetryAsync(
                    new MissionRetrySubmission { LobbyCode = LobbyCode }, ParticipantUserId);
                DistressSignalConfirmation c9 = await client.SubmitDistressSignalAsync(
                    new DistressSignalSubmission { LobbyCode = LobbyCode }, ParticipantUserId);
                DepartureResolutionConfirmation c10 = await client.SubmitDepartureResolutionVoteAsync(
                    new DepartureResolutionVoteSubmission { LobbyCode = LobbyCode }, ParticipantUserId);
                bool allSucceeded = c1 != null && c2 != null && c3 != null && c4 != null &&
                    c5 != null && c6.IsAccepted && c7 != null && c8 != null && c9 != null && c10 != null;

                Assert.That(allSucceeded, Is.True);
            }
        }

        [Test]
        public async Task GetPlayerMatchAsync_JoinLobbyRejected_ThrowsMatchUnavailable()
        {
            _channel.JoinLobbyByCode(LobbyCode, ParticipantUserId).Returns(new LobbyResult { IsSuccess = false });

            MatchClientException caught = await CaptureMatchExceptionAsync();

            Assert.That(caught.Detail.FailureKind, Is.EqualTo(MatchClientFailureKind.MatchUnavailable));
        }

        [Test]
        public async Task GetPlayerMatchAsync_LobbyNotInGame_LeavesLobbyAndThrowsMatchUnavailable()
        {
            int leaveCalls = ZeroCount;
            _channel.JoinLobbyByCode(LobbyCode, ParticipantUserId).Returns(new LobbyResult
            {
                IsSuccess = true,
                Lobby = new Lobby { LobbyCode = LobbyCode, Status = LobbyStatusWaiting }
            });
            _channel.When(channel => channel.LeaveLobby(LobbyCode, ParticipantUserId)).Do(_ => leaveCalls++);

            MatchClientException caught = await CaptureMatchExceptionAsync();
            bool leftAndRejected = leaveCalls == SingleCount &&
                caught.Detail.FailureKind == MatchClientFailureKind.MatchUnavailable;

            Assert.That(leftAndRejected, Is.True);
        }

        [Test]
        public async Task GetPlayerMatchAsync_LobbyNotInGameAndLeaveThrowsTimeout_StillThrowsMatchUnavailable()
        {
            _channel.JoinLobbyByCode(LobbyCode, ParticipantUserId).Returns(new LobbyResult
            {
                IsSuccess = true,
                Lobby = new Lobby { LobbyCode = LobbyCode, Status = LobbyStatusWaiting }
            });
            _channel.When(channel => channel.LeaveLobby(LobbyCode, ParticipantUserId))
                .Do(_ => throw new TimeoutException(TimeoutFailureMessage));

            MatchClientException caught = await CaptureMatchExceptionAsync();

            Assert.That(caught.Detail.FailureKind, Is.EqualTo(MatchClientFailureKind.MatchUnavailable));
        }

        [Test]
        public async Task ExecuteMatchOperation_MatchAccessFault_TranslatesToAccessDenied()
        {
            _channel.GetPlayerMatch(LobbyCode, ParticipantUserId).Returns(_ =>
                throw new FaultException<MatchAccessFault>(
                    new MatchAccessFault { FailureCode = FaultParticipantNotAllowed }));

            MatchClientException caught = await CaptureMatchExceptionAsync();
            bool translated = caught.Detail.FailureKind == MatchClientFailureKind.AccessDenied &&
                caught.Detail.FailureCode == FaultParticipantNotAllowed;

            Assert.That(translated, Is.True);
        }

        [Test]
        public async Task ExecuteMatchOperation_RadioCommunicationFault_TranslatesToRadioRejected()
        {
            _channel.GetPlayerMatch(LobbyCode, ParticipantUserId).Returns(_ =>
                throw new FaultException<RadioCommunicationFault>(
                    new RadioCommunicationFault { FailureReason = RadioCommunicationFailureReason.InvalidSubmission }));

            MatchClientException caught = await CaptureMatchExceptionAsync();

            Assert.That(caught.Detail.FailureKind, Is.EqualTo(MatchClientFailureKind.RadioCommunicationRejected));
        }

        [Test]
        public async Task ExecuteMatchOperation_MissionPreparationFault_TranslatesToPreparationRejected()
        {
            _channel.GetPlayerMatch(LobbyCode, ParticipantUserId).Returns(_ =>
                throw new FaultException<MissionPreparationFault>(
                    new MissionPreparationFault { FailureReason = MissionPreparationFailureReason.InvalidSubmission }));

            MatchClientException caught = await CaptureMatchExceptionAsync();

            Assert.That(caught.Detail.FailureKind, Is.EqualTo(MatchClientFailureKind.MissionPreparationRejected));
        }

        [Test]
        public async Task ExecuteMatchOperation_DistressSignalFault_TranslatesToDistressRejected()
        {
            _channel.GetPlayerMatch(LobbyCode, ParticipantUserId).Returns(_ =>
                throw new FaultException<DistressSignalFault>(
                    new DistressSignalFault { FailureReason = DistressSignalFailureReason.InvalidSubmission }));

            MatchClientException caught = await CaptureMatchExceptionAsync();

            Assert.That(caught.Detail.FailureKind, Is.EqualTo(MatchClientFailureKind.DistressSignalRejected));
        }

        [Test]
        public async Task ExecuteMatchOperation_DepartureResolutionFault_TranslatesToDepartureRejected()
        {
            _channel.GetPlayerMatch(LobbyCode, ParticipantUserId).Returns(_ =>
                throw new FaultException<DepartureResolutionFault>(
                    new DepartureResolutionFault
                    {
                        FailureReason = DepartureResolutionFailureReason.VotingNotActive
                    }));

            MatchClientException caught = await CaptureMatchExceptionAsync();

            Assert.That(caught.Detail.FailureKind, Is.EqualTo(MatchClientFailureKind.DepartureResolutionRejected));
        }

        [Test]
        public async Task ExecuteMatchOperation_UntypedFaultException_TranslatesToMatchUnavailable()
        {
            _channel.GetPlayerMatch(LobbyCode, ParticipantUserId)
                .Returns(_ => throw new FaultException(GenericFaultMessage));

            MatchClientException caught = await CaptureMatchExceptionAsync();

            Assert.That(caught.Detail.FailureKind, Is.EqualTo(MatchClientFailureKind.MatchUnavailable));
        }

        [Test]
        public async Task ExecuteMatchOperation_CommunicationException_AbortsChannelAndThrowsCommunicationLost()
        {
            int abortCalls = ZeroCount;
            ((IClientChannel)_channel).When(channel => channel.Abort()).Do(_ => abortCalls++);
            _channel.GetPlayerMatch(LobbyCode, ParticipantUserId)
                .Returns(_ => throw new CommunicationException(CommunicationFailureMessage));

            MatchClientException caught = await CaptureMatchExceptionAsync();
            bool handled = abortCalls == SingleCount &&
                caught.Detail.FailureKind == MatchClientFailureKind.CommunicationLost;

            Assert.That(handled, Is.True);
        }

        [Test]
        public async Task ExecuteMatchOperation_TimeoutException_AbortsChannelAndThrowsTimeout()
        {
            int abortCalls = ZeroCount;
            ((IClientChannel)_channel).When(channel => channel.Abort()).Do(_ => abortCalls++);
            _channel.GetPlayerMatch(LobbyCode, ParticipantUserId)
                .Returns(_ => throw new TimeoutException(TimeoutFailureMessage));

            MatchClientException caught = await CaptureMatchExceptionAsync();
            bool handled = abortCalls == SingleCount &&
                caught.Detail.FailureKind == MatchClientFailureKind.Timeout;

            Assert.That(handled, Is.True);
        }

        private LobbyMatchClient CreateClient()
        {
            return new LobbyMatchClient(() => _proxy, () => { }, _logger);
        }

        private async Task<MatchClientException> CaptureMatchExceptionAsync()
        {
            MatchClientException caught = null;
            using (LobbyMatchClient client = CreateClient())
            {
                try
                {
                    await client.GetPlayerMatchAsync(LobbyCode, ParticipantUserId);
                }
                catch (MatchClientException ex)
                {
                    caught = ex;
                }
            }

            return caught;
        }

        private static PlayerMatchSnapshot CreateSnapshot(Guid matchId)
        {
            return new PlayerMatchSnapshot
            {
                MatchId = matchId,
                MissionPreparation = new PlayerMissionPreparationSnapshot
                {
                    MissionAttemptId = AttemptId
                }
            };
        }
    }
}
