using System;
using System.Collections.Generic;
using System.Linq;
using System.ServiceModel;
using System.Threading;
using System.Threading.Tasks;
using Model.Services;
using Model.Session;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions.Ports;
using BlindObjectiveResponseSubmissionContract = Model.GameServices.BlindObjectiveResponseSubmission;
using CardPlayDecisionContract = Model.GameServices.CardPlayDecision;
using CardPlaySubmissionContract = Model.GameServices.CardPlaySubmission;
using DepartureResolutionConfirmationContract = Model.GameServices.DepartureResolutionConfirmation;
using DepartureResolutionFailureReasonContract = Model.GameServices.DepartureResolutionFailureReason;
using DepartureResolutionFaultContract = Model.GameServices.DepartureResolutionFault;
using DepartureResolutionVoteSubmissionContract = Model.GameServices.DepartureResolutionVoteSubmission;
using DistressSignalConfirmationContract = Model.GameServices.DistressSignalConfirmation;
using DistressSignalFailureReasonContract = Model.GameServices.DistressSignalFailureReason;
using DistressSignalFaultContract = Model.GameServices.DistressSignalFault;
using DistressSignalSubmissionContract = Model.GameServices.DistressSignalSubmission;
using HeartNineIdentificationSubmissionContract = Model.GameServices.HeartNineIdentificationSubmission;
using LeaveMatchConfirmationContract = Model.GameServices.LeaveMatchConfirmation;
using LobbyContract = Model.GameServices.Lobby;
using LobbyResultContract = Model.GameServices.LobbyResult;
using MatchAccessFailureReasonContract = Model.GameServices.MatchAccessFailureReason;
using MatchAccessFaultContract = Model.GameServices.MatchAccessFault;
using MatchDepartureOutcomeStatusContract = Model.GameServices.MatchDepartureOutcomeStatus;
using MissionObjectiveDraftDecisionContract = Model.GameServices.MissionObjectiveDraftDecision;
using MissionObjectiveDraftSubmissionContract = Model.GameServices.MissionObjectiveDraftSubmission;
using MissionPreparationConfirmationContract = Model.GameServices.MissionPreparationConfirmation;
using MissionPreparationFailureReasonContract = Model.GameServices.MissionPreparationFailureReason;
using MissionPreparationFaultContract = Model.GameServices.MissionPreparationFault;
using MissionRetryDecisionContract = Model.GameServices.MissionRetryDecision;
using MissionRetrySubmissionContract = Model.GameServices.MissionRetrySubmission;
using MissionRoleAssignmentSubmissionContract = Model.GameServices.MissionRoleAssignmentSubmission;
using MissionTrickDistributionSubmissionContract = Model.GameServices.MissionTrickDistributionSubmission;
using PlayerMatchSnapshotContract = Model.GameServices.PlayerMatchSnapshot;
using PlayerMissionPreparationSnapshotContract = Model.GameServices.PlayerMissionPreparationSnapshot;
using RadioCommunicationConfirmationContract = Model.GameServices.RadioCommunicationConfirmation;
using RadioCommunicationFailureReasonContract = Model.GameServices.RadioCommunicationFailureReason;
using RadioCommunicationFaultContract = Model.GameServices.RadioCommunicationFault;
using RadioCommunicationSubmissionContract = Model.GameServices.RadioCommunicationSubmission;

namespace Client.Model.Tests.Match
{
    [TestFixture]
    [NonParallelizable]
    public sealed class TestsLobbyMatchClient
    {
        private const int UserId = 7;
        private const int UnassignedUserId = 0;
        private const int GuestUserId = -15;
        private const int MissionAttemptId = 3;
        private const int EntriesAfterReconnection = 2;
        private const int OverlapObservationMilliseconds = 200;
        private const byte WaitingLobbyStatus = 1;
        private const byte InGameLobbyStatus = 2;
        private const string LobbyCode = "ABC123";
        private const string GuestToken = "guest-token";
        private const string FaultReasonText = "Rejected";

        private static readonly Guid MatchId = new Guid("5f1c4f0e-6f0b-4a53-9f0e-000000000001");
        private static readonly Guid SubmissionId = new Guid("5f1c4f0e-6f0b-4a53-9f0e-000000000002");

        private ILobbyServiceClient _connection;
        private Action _ensureClientIsOpen;
        private LobbyMatchClient _client;
        private Task _waitingRequest;
        private bool _haveRequestsOverlapped;

        [SetUp]
        public void SetUp()
        {
            _connection = Substitute.For<ILobbyServiceClient>();
            _connection.State.Returns(CommunicationState.Opened);
            ConfigureEntryDecision(CreateEntryDecision(InGameLobbyStatus));
            _connection.GetPlayerMatch(LobbyCode, UserId).Returns(CreateMatch());
            _ensureClientIsOpen = Substitute.For<Action>();
            _client = new LobbyMatchClient(() => _connection, _ensureClientIsOpen, Substitute.For<ILoggerService>());
            _waitingRequest = null;
            _haveRequestsOverlapped = false;
            UserSession.Current.SetUser(new UserSessionData { IdUser = UnassignedUserId });
        }

        [TearDown]
        public void TearDown()
        {
            _client.Dispose();
            UserSession.Current.ClearSession();
        }

        [Test]
        public async Task GetPlayerMatchAsync_ServerAnswers_ReturnsMatchAsync()
        {
            PlayerMatchSnapshot match = await _client.GetPlayerMatchAsync(LobbyCode, UserId);

            Assert.That(match.MatchId, Is.EqualTo(MatchId));
        }

        [Test]
        public async Task GetPlayerMatchAsync_ServerAnswers_ObservesMissionAttemptAsync()
        {
            await _client.GetPlayerMatchAsync(LobbyCode, UserId);

            bool isConnected = _client.IsMatchParticipantConnected(MatchId, MissionAttemptId);

            Assert.That(isConnected, Is.True);
        }

        [Test]
        public async Task LeaveMatchAsync_ServerConfirms_ReportsProcessingAsync()
        {
            var response = new LeaveMatchConfirmationContract { IsProcessed = true };
            _connection.LeaveMatch(LobbyCode, UserId).Returns(response);

            LeaveMatchConfirmation confirmation = await _client.LeaveMatchAsync(LobbyCode, UserId);

            Assert.That(confirmation.IsProcessed, Is.True);
        }

        [Test]
        public async Task LeaveMatchAsync_MatchWasObserved_ForgetsMatchAsync()
        {
            await _client.GetPlayerMatchAsync(LobbyCode, UserId);

            await _client.LeaveMatchAsync(LobbyCode, UserId);

            Assert.That(_client.IsMatchParticipantConnected(MatchId, MissionAttemptId), Is.False);
        }

        [Test]
        public async Task IdentifyHeartNineOwnerAsync_ServerAnswers_ReturnsAnswerToSubmissionAsync()
        {
            var submission = new HeartNineIdentificationSubmission { LobbyCode = LobbyCode, MatchId = MatchId };
            var response = new MissionPreparationConfirmationContract { MissionPreparationSubmissionId = SubmissionId };
            _connection.IdentifyHeartNineOwner(
                Arg.Is<HeartNineIdentificationSubmissionContract>(contract => contract.MatchId == MatchId), UserId)
                .Returns(response);

            MissionPreparationConfirmation confirmation = await _client.IdentifyHeartNineOwnerAsync(submission, UserId);

            Assert.That(confirmation.MissionPreparationSubmissionId, Is.EqualTo(SubmissionId));
        }

        [Test]
        public async Task AssignMissionTrickDistributionAsync_ServerAnswers_ReturnsAnswerToSubmissionAsync()
        {
            var submission = new MissionTrickDistributionSubmission { LobbyCode = LobbyCode, MatchId = MatchId };
            var response = new MissionPreparationConfirmationContract { MissionPreparationSubmissionId = SubmissionId };
            _connection.AssignMissionTrickDistribution(
                Arg.Is<MissionTrickDistributionSubmissionContract>(contract => contract.MatchId == MatchId), UserId)
                .Returns(response);

            MissionPreparationConfirmation confirmation = await _client.AssignMissionTrickDistributionAsync(submission,
                UserId);

            Assert.That(confirmation.MissionPreparationSubmissionId, Is.EqualTo(SubmissionId));
        }

        [Test]
        public async Task AssignMissionRoleAsync_ServerAnswers_ReturnsAnswerToSubmissionAsync()
        {
            var submission = new MissionRoleAssignmentSubmission { LobbyCode = LobbyCode, MatchId = MatchId };
            var response = new MissionPreparationConfirmationContract { MissionPreparationSubmissionId = SubmissionId };
            _connection.AssignMissionRole(
                Arg.Is<MissionRoleAssignmentSubmissionContract>(contract => contract.MatchId == MatchId), UserId)
                .Returns(response);

            MissionPreparationConfirmation confirmation = await _client.AssignMissionRoleAsync(submission, UserId);

            Assert.That(confirmation.MissionPreparationSubmissionId, Is.EqualTo(SubmissionId));
        }

        [Test]
        public async Task RespondToBlindObjectivesAsync_ServerAnswers_ReturnsAnswerToSubmissionAsync()
        {
            var submission = new BlindObjectiveResponseSubmission { LobbyCode = LobbyCode, MatchId = MatchId };
            var response = new MissionPreparationConfirmationContract { MissionPreparationSubmissionId = SubmissionId };
            _connection.RespondToBlindObjectives(
                Arg.Is<BlindObjectiveResponseSubmissionContract>(contract => contract.MatchId == MatchId), UserId)
                .Returns(response);

            MissionPreparationConfirmation confirmation = await _client.RespondToBlindObjectivesAsync(submission,
                UserId);

            Assert.That(confirmation.MissionPreparationSubmissionId, Is.EqualTo(SubmissionId));
        }

        [Test]
        public async Task SubmitRadioCommunicationAsync_ServerAnswers_ReturnsAnswerToSubmissionAsync()
        {
            var submission = new RadioCommunicationSubmission { LobbyCode = LobbyCode, MatchId = MatchId };
            var response = new RadioCommunicationConfirmationContract { RadioCommunicationSubmissionId = SubmissionId };
            _connection.SubmitRadioCommunication(
                Arg.Is<RadioCommunicationSubmissionContract>(contract => contract.MatchId == MatchId), UserId)
                .Returns(response);

            RadioCommunicationConfirmation confirmation = await _client.SubmitRadioCommunicationAsync(submission,
                UserId);

            Assert.That(confirmation.RadioCommunicationSubmissionId, Is.EqualTo(SubmissionId));
        }

        [Test]
        public async Task PlayCardAsync_ServerAnswers_ReturnsAnswerToSubmissionAsync()
        {
            var submission = new CardPlaySubmission { LobbyCode = LobbyCode, MatchId = MatchId };
            var response = new CardPlayDecisionContract { CardPlaySubmissionId = SubmissionId };
            _connection.PlayCard(Arg.Is<CardPlaySubmissionContract>(contract => contract.MatchId == MatchId), UserId)
                .Returns(response);

            CardPlayDecision decision = await _client.PlayCardAsync(submission, UserId);

            Assert.That(decision.CardPlaySubmissionId, Is.EqualTo(SubmissionId));
        }

        [Test]
        public async Task ProcessObjectiveDraftActionAsync_ServerAnswers_ReturnsAnswerToSubmissionAsync()
        {
            var submission = new MissionObjectiveDraftSubmission { LobbyCode = LobbyCode, MatchId = MatchId };
            var response = new MissionObjectiveDraftDecisionContract { ObjectiveDraftSubmissionId = SubmissionId };
            _connection.ProcessObjectiveDraftAction(
                Arg.Is<MissionObjectiveDraftSubmissionContract>(contract => contract.MatchId == MatchId), UserId)
                .Returns(response);

            MissionObjectiveDraftDecision decision = await _client.ProcessObjectiveDraftActionAsync(submission, UserId);

            Assert.That(decision.ObjectiveDraftSubmissionId, Is.EqualTo(SubmissionId));
        }

        [Test]
        public async Task ConfirmMissionRetryAsync_ServerAnswers_ReturnsAnswerToSubmissionAsync()
        {
            var submission = new MissionRetrySubmission { LobbyCode = LobbyCode, MatchId = MatchId };
            var response = new MissionRetryDecisionContract { IsAccepted = true };
            _connection.ConfirmMissionRetry(
                Arg.Is<MissionRetrySubmissionContract>(contract => contract.MatchId == MatchId), UserId)
                .Returns(response);

            MissionRetryDecision decision = await _client.ConfirmMissionRetryAsync(submission, UserId);

            Assert.That(decision.IsAccepted, Is.True);
        }

        [Test]
        public async Task SubmitDistressSignalAsync_ServerAnswers_ReturnsAnswerToSubmissionAsync()
        {
            var submission = new DistressSignalSubmission { LobbyCode = LobbyCode, MatchId = MatchId };
            var response = new DistressSignalConfirmationContract { IsExecuted = true };
            _connection.SubmitDistressSignal(
                Arg.Is<DistressSignalSubmissionContract>(contract => contract.MatchId == MatchId), UserId)
                .Returns(response);

            DistressSignalConfirmation confirmation = await _client.SubmitDistressSignalAsync(submission, UserId);

            Assert.That(confirmation.IsExecuted, Is.True);
        }

        [Test]
        public async Task SubmitDepartureResolutionVoteAsync_ServerAnswers_ReturnsAnswerToSubmissionAsync()
        {
            var submission = new DepartureResolutionVoteSubmission { LobbyCode = LobbyCode, MatchId = MatchId };
            var response = new DepartureResolutionConfirmationContract
            {
                ResolutionStatus = MatchDepartureOutcomeStatusContract.ReturnedToLobby
            };
            _connection.SubmitDepartureResolutionVote(
                Arg.Is<DepartureResolutionVoteSubmissionContract>(contract => contract.MatchId == MatchId), UserId)
                .Returns(response);

            DepartureResolutionConfirmation confirmation = await _client.SubmitDepartureResolutionVoteAsync(submission,
                UserId);

            Assert.That(confirmation.ResolutionStatus, Is.EqualTo(MatchDepartureOutcomeStatus.ReturnedToLobby));
        }

        [Test]
        public async Task GetPlayerMatchAsync_ParticipantIsRegistered_JoinsRoomOnceAsync()
        {
            await _client.GetPlayerMatchAsync(LobbyCode, UserId);

            await _client.GetPlayerMatchAsync(LobbyCode, UserId);

            Assert.That(CountConnectionCalls(nameof(ILobbyServiceClient.JoinLobbyByCode)), Is.EqualTo(1));
        }

        [Test]
        public async Task GetPlayerMatchAsync_GuestReturns_PreservesIssuedIdentityAsync()
        {
            LobbyResultContract entryDecision = CreateEntryDecision(InGameLobbyStatus);
            entryDecision.GuestUserId = GuestUserId;
            entryDecision.GuestSessionToken = GuestToken;
            ConfigureEntryDecision(entryDecision);

            await _client.GetPlayerMatchAsync(LobbyCode, UserId);

            Assert.That(UserSession.Current.CurrentUser.GuestSessionToken, Is.EqualTo(GuestToken));
        }

        [Test]
        public void GetPlayerMatchAsync_EntryIsRejected_ReportsUnavailableMatch()
        {
            ConfigureEntryDecision(new LobbyResultContract());

            MatchClientException failure = CaptureMatchFailure();

            Assert.That(failure.Detail.FailureKind, Is.EqualTo(MatchClientFailureKind.MatchUnavailable));
        }

        [Test]
        public void GetPlayerMatchAsync_EntryOmitsRoom_ReportsUnavailableMatch()
        {
            ConfigureEntryDecision(new LobbyResultContract { IsSuccess = true });

            MatchClientException failure = CaptureMatchFailure();

            Assert.That(failure.Detail.FailureKind, Is.EqualTo(MatchClientFailureKind.MatchUnavailable));
        }

        [Test]
        public void GetPlayerMatchAsync_RoomIsWaiting_ReportsUnavailableMatch()
        {
            ConfigureEntryDecision(CreateEntryDecision(WaitingLobbyStatus));

            MatchClientException failure = CaptureMatchFailure();

            Assert.That(failure.Detail.FailureKind, Is.EqualTo(MatchClientFailureKind.MatchUnavailable));
        }

        [Test]
        public void GetPlayerMatchAsync_RoomIsWaiting_LeavesRoom()
        {
            ConfigureEntryDecision(CreateEntryDecision(WaitingLobbyStatus));

            CaptureMatchFailure();

            Assert.That(CountConnectionCalls(nameof(ILobbyServiceClient.LeaveLobby)), Is.EqualTo(1));
        }

        [TestCaseSource(nameof(CreateFailureCases))]
        public void GetPlayerMatchAsync_RequestFails_ReportsFailureKind(Exception requestFailure,
            MatchClientFailureKind expectedKind)
        {
            ConfigureMatchFailure(requestFailure);

            MatchClientException failure = CaptureMatchFailure();

            Assert.That(failure.Detail.FailureKind, Is.EqualTo(expectedKind));
        }

        [TestCase(typeof(CommunicationException))]
        [TestCase(typeof(TimeoutException))]
        public void GetPlayerMatchAsync_ConnectionFails_AbortsChannel(Type failureType)
        {
            ConfigureMatchFailure((Exception)Activator.CreateInstance(failureType));

            CaptureMatchFailure();

            Assert.That(CountConnectionCalls(nameof(ILobbyServiceClient.Abort)), Is.EqualTo(1));
        }

        [TestCase(CommunicationState.Faulted)]
        [TestCase(CommunicationState.Closed)]
        public async Task GetPlayerMatchAsync_ChannelIsReplaced_JoinsRoomAgainAsync(CommunicationState channelState)
        {
            await _client.GetPlayerMatchAsync(LobbyCode, UserId);
            _connection.State.Returns(channelState);

            await _client.GetPlayerMatchAsync(LobbyCode, UserId);

            Assert.That(CountConnectionCalls(nameof(ILobbyServiceClient.JoinLobbyByCode)),
                Is.EqualTo(EntriesAfterReconnection));
        }

        [Test]
        public async Task GetPlayerMatchAsync_BeforeRequest_EnsuresClientIsOpenAsync()
        {
            await _client.GetPlayerMatchAsync(LobbyCode, UserId);

            Assert.That(_ensureClientIsOpen.ReceivedCalls().Count(), Is.EqualTo(1));
        }

        [Test]
        public async Task LeaveMatchAsync_AnotherRequestIsRunning_WaitsForItsTurnAsync()
        {
            using (var firstRequestStarted = new ManualResetEventSlim())
            using (var secondRequestStarted = new ManualResetEventSlim())
            {
                _connection.GetPlayerMatch(LobbyCode, UserId)
                    .Returns(_ => ObserveOverlap(firstRequestStarted, secondRequestStarted));
                _connection.When(connection => connection.LeaveMatch(LobbyCode, UserId))
                    .Do(_ => secondRequestStarted.Set());

                Task firstRequest = _client.GetPlayerMatchAsync(LobbyCode, UserId);
                firstRequestStarted.Wait();
                await Task.WhenAll(firstRequest, _client.LeaveMatchAsync(LobbyCode, UserId));
            }

            Assert.That(_haveRequestsOverlapped, Is.False);
        }

        [Test]
        public async Task Dispose_RequestIsRunning_PreservesMatchAsync()
        {
            _connection.GetPlayerMatch(LobbyCode, UserId).Returns(_ => DisposeAndCreateMatch());

            PlayerMatchSnapshot match = await _client.GetPlayerMatchAsync(LobbyCode, UserId);

            Assert.That(match.MatchId, Is.EqualTo(MatchId));
        }

        [Test]
        public void Dispose_RunningRequestFails_PreservesFailureKind()
        {
            _connection.GetPlayerMatch(LobbyCode, UserId).Returns(_ => DisposeAndTimeOut());

            MatchClientException failure = CaptureMatchFailure();

            Assert.That(failure.Detail.FailureKind, Is.EqualTo(MatchClientFailureKind.Timeout));
        }

        [Test]
        public async Task Dispose_AnotherRequestIsWaiting_RejectsWaitingRequestAsync()
        {
            _connection.GetPlayerMatch(LobbyCode, UserId).Returns(_ => QueueDepartureAndDispose());

            await _client.GetPlayerMatchAsync(LobbyCode, UserId);
            MatchClientException failure = Assert.ThrowsAsync<MatchClientException>(() => _waitingRequest);

            Assert.That(failure.Detail.FailureKind, Is.EqualTo(MatchClientFailureKind.CommunicationLost));
        }

        [Test]
        public void Dispose_ParticipantIsReturningToRoom_ReportsLostCommunication()
        {
            _connection.JoinLobbyByCode(LobbyCode, UserId).Returns(_ => DisposeAndAcceptEntry());

            MatchClientException failure = CaptureMatchFailure();

            Assert.That(failure.Detail.FailureKind, Is.EqualTo(MatchClientFailureKind.CommunicationLost));
        }

        [Test]
        public void GetPlayerMatchAsync_ClientIsDisposed_DoesNotReopenChannel()
        {
            _client.Dispose();

            CaptureMatchFailure();

            Assert.That(_ensureClientIsOpen.ReceivedCalls(), Is.Empty);
        }

        [Test]
        public async Task GetPlayerMatchAsync_AfterCommunicationFailure_JoinsRoomAgainAsync()
        {
            _connection.GetPlayerMatch(LobbyCode, UserId).Returns(_ => throw new CommunicationException(),
                _ => CreateMatch());
            CaptureMatchFailure();

            await _client.GetPlayerMatchAsync(LobbyCode, UserId);

            Assert.That(CountConnectionCalls(nameof(ILobbyServiceClient.JoinLobbyByCode)),
                Is.EqualTo(EntriesAfterReconnection));
        }

        [Test]
        public void GetPlayerMatchAsync_AccessFaultWithoutDetail_OmitsAccessFault()
        {
            ConfigureMatchFailure(new FaultException<MatchAccessFaultContract>(null, FaultReasonText));

            MatchClientException failure = CaptureMatchFailure();

            Assert.That(failure.Detail.AccessFault, Is.Null);
        }

        [Test]
        public void GetPlayerMatchAsync_AccessFaultArrives_ReportsReason()
        {
            var fault = new MatchAccessFaultContract
            {
                FailureReason = MatchAccessFailureReasonContract.RequestLimitReached
            };
            ConfigureMatchFailure(new FaultException<MatchAccessFaultContract>(fault, FaultReasonText));

            MatchClientException failure = CaptureMatchFailure();

            Assert.That(failure.Detail.AccessFailureReason, Is.EqualTo(MatchAccessFailureReason.RequestLimitReached));
        }

        [Test]
        public void GetPlayerMatchAsync_RadioFaultArrives_ReportsReason()
        {
            var fault = new RadioCommunicationFaultContract
            {
                FailureReason = RadioCommunicationFailureReasonContract.DisruptedUntilTrick
            };
            ConfigureMatchFailure(new FaultException<RadioCommunicationFaultContract>(fault, FaultReasonText));

            MatchClientException failure = CaptureMatchFailure();

            Assert.That(failure.Detail.RadioFailureReason,
                Is.EqualTo(RadioCommunicationFailureReason.DisruptedUntilTrick));
        }

        [Test]
        public void GetPlayerMatchAsync_PreparationFaultArrives_ReportsReason()
        {
            var fault = new MissionPreparationFaultContract
            {
                FailureReason = MissionPreparationFailureReasonContract.CaptainRequired
            };
            ConfigureMatchFailure(new FaultException<MissionPreparationFaultContract>(fault, FaultReasonText));

            MatchClientException failure = CaptureMatchFailure();

            Assert.That(failure.Detail.PreparationFailureReason,
                Is.EqualTo(MissionPreparationFailureReason.CaptainRequired));
        }

        [Test]
        public void GetPlayerMatchAsync_DistressFaultArrives_ReportsReason()
        {
            var fault = new DistressSignalFaultContract
            {
                FailureReason = DistressSignalFailureReasonContract.TrickAlreadyStarted
            };
            ConfigureMatchFailure(new FaultException<DistressSignalFaultContract>(fault, FaultReasonText));

            MatchClientException failure = CaptureMatchFailure();

            Assert.That(failure.Detail.DistressFailureReason,
                Is.EqualTo(DistressSignalFailureReason.TrickAlreadyStarted));
        }

        [Test]
        public void GetPlayerMatchAsync_DepartureFaultArrives_ReportsReason()
        {
            var fault = new DepartureResolutionFaultContract
            {
                FailureReason = DepartureResolutionFailureReasonContract.AlreadyVoted
            };
            ConfigureMatchFailure(new FaultException<DepartureResolutionFaultContract>(fault, FaultReasonText));

            MatchClientException failure = CaptureMatchFailure();

            Assert.That(failure.Detail.DepartureFailureReason,
                Is.EqualTo(DepartureResolutionFailureReason.AlreadyVoted));
        }

        private void ConfigureEntryDecision(LobbyResultContract entryDecision)
        {
            _connection.JoinLobbyByCode(LobbyCode, UserId).Returns(entryDecision);
        }

        private void ConfigureMatchFailure(Exception failure)
        {
            _connection.GetPlayerMatch(LobbyCode, UserId).Returns(_ => throw failure);
        }

        private MatchClientException CaptureMatchFailure()
        {
            return Assert.ThrowsAsync<MatchClientException>(() => _client.GetPlayerMatchAsync(LobbyCode, UserId));
        }

        private PlayerMatchSnapshotContract ObserveOverlap(ManualResetEventSlim firstRequestStarted,
            ManualResetEventSlim secondRequestStarted)
        {
            firstRequestStarted.Set();
            _haveRequestsOverlapped = secondRequestStarted.Wait(OverlapObservationMilliseconds);
            return CreateMatch();
        }

        private PlayerMatchSnapshotContract DisposeAndCreateMatch()
        {
            _client.Dispose();
            return CreateMatch();
        }

        private PlayerMatchSnapshotContract DisposeAndTimeOut()
        {
            _client.Dispose();
            throw new TimeoutException();
        }

        private PlayerMatchSnapshotContract QueueDepartureAndDispose()
        {
            _waitingRequest = _client.LeaveMatchAsync(LobbyCode, UserId);
            return DisposeAndCreateMatch();
        }

        private LobbyResultContract DisposeAndAcceptEntry()
        {
            _client.Dispose();
            _connection = null;
            return CreateEntryDecision(InGameLobbyStatus);
        }

        private int CountConnectionCalls(string methodName)
        {
            return _connection.ReceivedCalls().Count(call => call.GetMethodInfo().Name == methodName);
        }

        private static IEnumerable<TestCaseData> CreateFailureCases()
        {
            yield return CreateFaultCase(new MatchAccessFaultContract(), MatchClientFailureKind.AccessDenied);
            yield return CreateFaultCase(new RadioCommunicationFaultContract(),
                MatchClientFailureKind.RadioCommunicationRejected);
            yield return CreateFaultCase(new MissionPreparationFaultContract(),
                MatchClientFailureKind.MissionPreparationRejected);
            yield return CreateFaultCase(new DistressSignalFaultContract(),
                MatchClientFailureKind.DistressSignalRejected);
            yield return CreateFaultCase(new DepartureResolutionFaultContract(),
                MatchClientFailureKind.DepartureResolutionRejected);
            yield return new TestCaseData(new FaultException(), MatchClientFailureKind.MatchUnavailable);
            yield return new TestCaseData(new CommunicationException(), MatchClientFailureKind.CommunicationLost);
            yield return new TestCaseData(new TimeoutException(), MatchClientFailureKind.Timeout);
            yield return new TestCaseData(new ObjectDisposedException(nameof(ILobbyServiceClient)),
                MatchClientFailureKind.CommunicationLost);
        }

        private static TestCaseData CreateFaultCase<TDetail>(TDetail detail, MatchClientFailureKind expectedKind)
        {
            return new TestCaseData(new FaultException<TDetail>(detail), expectedKind);
        }

        private static LobbyResultContract CreateEntryDecision(byte lobbyStatus)
        {
            return new LobbyResultContract { IsSuccess = true, Lobby = new LobbyContract { Status = lobbyStatus } };
        }

        private static PlayerMatchSnapshotContract CreateMatch()
        {
            return new PlayerMatchSnapshotContract
            {
                MatchId = MatchId,
                MissionPreparation = new PlayerMissionPreparationSnapshotContract
                {
                    MissionAttemptId = MissionAttemptId
                }
            };
        }
    }
}
