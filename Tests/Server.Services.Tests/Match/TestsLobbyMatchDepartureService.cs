using System;
using System.ServiceModel;

using Application.Models;
using Application.Ports;
using NSubstitute;
using NUnit.Framework;
using Services.DataContracts;
using Services.Services;
using TestSupport;

namespace Server.Services.Tests.Match
{
    [TestFixture]
    public sealed class TestsLobbyMatchDepartureService
    {
        private const string ValidLobbyCode = "DEP01";
        private const string OversizedLobbyCode = "12345678901234567";
        private const string WhitespaceLobbyCode = "   ";
        private const string FaultInvalidSubmission = "InvalidSubmission";
        private const string ArgumentFailureMessage = "Invalid vote argument";
        private const string InvalidOperationFailureMessage = "Vote state unavailable";

        private const int ParticipantUserId = 10;
        private const int SecondaryUserId = 11;
        private const long VotingVersion = 15L;
        private const long ImplicitVersion = 22L;
        private const long ReturnedVersion = 30L;
        private const long ChangedVersion = 31L;
        private const long ZeroVersion = 0L;

        private ILobbyUseCase _lobbyUseCase;
        private IMatchUseCase _matchUseCase;
        private bool _forgotten;
        private bool _returnedToLobbyNotified;
        private bool _lobbyStatePublished;
        private bool _unregistered;
        private long _broadcastVersion;
        private LobbyMatchDepartureService _service;

        [SetUp]
        public void SetUp()
        {
            _lobbyUseCase = Substitute.For<ILobbyUseCase>();
            _matchUseCase = Substitute.For<IMatchUseCase>();
            _lobbyUseCase.Match.Returns(_matchUseCase);
            _forgotten = false;
            _returnedToLobbyNotified = false;
            _lobbyStatePublished = false;
            _unregistered = false;
            _broadcastVersion = ZeroVersion;

            _service = new LobbyMatchDepartureService(_lobbyUseCase, new LobbyMatchDepartureCallbacks
            {
                EnsureParticipantAllowed = (_, __) => { },
                EnsureSessionBudget = () => { },
                UnregisterParticipantCallback = (_, __) => _unregistered = true,
                ForgetCallbackRoom = _ => _forgotten = true,
                NotifyMatchReturnedToLobby = (_, __) => _returnedToLobbyNotified = true,
                PublishLobbyState = _ => _lobbyStatePublished = true,
                BroadcastMatchStateChanged = (_, version) => _broadcastVersion = version
            });
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase(WhitespaceLobbyCode)]
        [TestCase(OversizedLobbyCode)]
        public void LeaveMatch_InvalidLobbyCode_ThrowsInvalidSubmissionFault(string lobbyCode)
        {
            FaultException<MatchAccessFault> fault = ExceptionCapture.Capture<FaultException<MatchAccessFault>>(
                () => _service.LeaveMatch(lobbyCode, ParticipantUserId));

            Assert.That(fault.Detail.FailureCode, Is.EqualTo(FaultInvalidSubmission));
        }

        [Test]
        public void LeaveMatch_LobbyLeaveFailed_ReturnsNotProcessedConfirmation()
        {
            _lobbyUseCase.LeaveLobby(ValidLobbyCode, ParticipantUserId)
                .Returns(new LobbyActionOutcome { IsSuccess = false });

            LeaveMatchConfirmation result = _service.LeaveMatch(ValidLobbyCode, ParticipantUserId);
            bool isNotProcessed = !result.IsProcessed &&
                result.ResolutionStatus == MatchDepartureOutcomeStatus.None;

            Assert.That(isNotProcessed, Is.True);
        }

        [Test]
        public void LeaveMatch_RoomDisbanded_UnregistersAndForgetsCallbackRoom()
        {
            _lobbyUseCase.LeaveLobby(ValidLobbyCode, ParticipantUserId).Returns(new LobbyActionOutcome
            {
                IsSuccess = true,
                IsRoomDisbanded = true
            });
            _matchUseCase.LeaveMatch(ValidLobbyCode, ParticipantUserId).Returns(new MatchDepartureOutcome
            {
                IsProcessed = true,
                ResolutionStatus = MatchDepartureResolutionStatus.None
            });

            LeaveMatchConfirmation result = _service.LeaveMatch(ValidLobbyCode, ParticipantUserId);
            bool cleanedUp = result.IsProcessed && _unregistered && _forgotten;

            Assert.That(cleanedUp, Is.True);
        }

        [Test]
        public void LeaveMatch_ReturnedToLobby_NotifiesReturnToLobby()
        {
            _lobbyUseCase.LeaveLobby(ValidLobbyCode, ParticipantUserId)
                .Returns(new LobbyActionOutcome { IsSuccess = true });
            _lobbyUseCase.ReturnLobbyToWaitingState(ValidLobbyCode)
                .Returns(new LobbyActionOutcome { IsSuccess = true });
            _matchUseCase.LeaveMatch(ValidLobbyCode, ParticipantUserId).Returns(new MatchDepartureOutcome
            {
                IsProcessed = true,
                DepartedUserId = ParticipantUserId,
                ResolutionStatus = MatchDepartureResolutionStatus.ReturnedToLobby
            });

            LeaveMatchConfirmation result = _service.LeaveMatch(ValidLobbyCode, ParticipantUserId);
            bool notified = result.IsProcessed &&
                result.ResolutionStatus == MatchDepartureOutcomeStatus.ReturnedToLobby &&
                _returnedToLobbyNotified;

            Assert.That(notified, Is.True);
        }

        [Test]
        public void LeaveMatch_VotingResolution_PublishesLobbyStateAndBroadcastsVersion()
        {
            _lobbyUseCase.LeaveLobby(ValidLobbyCode, ParticipantUserId)
                .Returns(new LobbyActionOutcome { IsSuccess = true });
            _matchUseCase.LeaveMatch(ValidLobbyCode, ParticipantUserId).Returns(new MatchDepartureOutcome
            {
                IsProcessed = true,
                CommittedMatchStateVersion = VotingVersion,
                ResolutionStatus = MatchDepartureResolutionStatus.VotingResolution
            });

            LeaveMatchConfirmation result = _service.LeaveMatch(ValidLobbyCode, ParticipantUserId);
            bool published = result.IsProcessed && _lobbyStatePublished && _broadcastVersion == VotingVersion;

            Assert.That(published, Is.True);
        }

        [Test]
        public void HandleImplicitMatchLeave_VotingResolution_BroadcastsCommittedVersion()
        {
            LobbyActionOutcome lobbyOutcome = new LobbyActionOutcome { IsSuccess = true };
            _matchUseCase.LeaveMatch(ValidLobbyCode, ParticipantUserId).Returns(new MatchDepartureOutcome
            {
                IsProcessed = true,
                CommittedMatchStateVersion = ImplicitVersion,
                ResolutionStatus = MatchDepartureResolutionStatus.VotingResolution
            });

            MatchDepartureOutcome result = _service.HandleImplicitMatchLeave(
                ValidLobbyCode, lobbyOutcome, ParticipantUserId);
            bool published = result.IsProcessed && _broadcastVersion == ImplicitVersion;

            Assert.That(published, Is.True);
        }

        [Test]
        public void SubmitDepartureResolutionVote_NullSubmission_ThrowsInvalidSubmissionFault()
        {
            FaultException<DepartureResolutionFault> fault =
                ExceptionCapture.Capture<FaultException<DepartureResolutionFault>>(
                    () => _service.SubmitDepartureResolutionVote(null, ParticipantUserId));

            Assert.That(fault.Detail.FailureReason, Is.EqualTo(DepartureResolutionFailureReason.InvalidSubmission));
        }

        [Test]
        public void SubmitDepartureResolutionVote_NoneOption_ThrowsInvalidSubmissionFault()
        {
            DepartureResolutionVoteSubmission submission = new DepartureResolutionVoteSubmission
            {
                LobbyCode = ValidLobbyCode,
                SelectedOption = MatchDepartureVoteOption.None
            };

            FaultException<DepartureResolutionFault> fault =
                ExceptionCapture.Capture<FaultException<DepartureResolutionFault>>(
                    () => _service.SubmitDepartureResolutionVote(submission, ParticipantUserId));

            Assert.That(fault.Detail.FailureReason, Is.EqualTo(DepartureResolutionFailureReason.InvalidSubmission));
        }

        [Test]
        public void SubmitDepartureResolutionVote_RejectedCommit_ThrowsMappedDepartureFault()
        {
            _matchUseCase.SubmitDepartureResolutionVote(Arg.Any<DepartureResolutionRequest>(), ParticipantUserId)
                .Returns(new DepartureResolutionCommit
                {
                    Rejection = DepartureResolutionRejection.VotingNotActive
                });
            DepartureResolutionVoteSubmission submission = CreateVoteSubmission(
                MatchDepartureVoteOption.RestartMissionWithThreePlayers);

            FaultException<DepartureResolutionFault> fault =
                ExceptionCapture.Capture<FaultException<DepartureResolutionFault>>(
                    () => _service.SubmitDepartureResolutionVote(submission, ParticipantUserId));

            Assert.That(fault.Detail.FailureReason, Is.EqualTo(DepartureResolutionFailureReason.VotingNotActive));
        }

        [Test]
        public void SubmitDepartureResolutionVote_ReturnedToLobby_NotifiesReturnAndReturnsVersion()
        {
            _lobbyUseCase.ReturnLobbyToWaitingState(ValidLobbyCode)
                .Returns(new LobbyActionOutcome { IsSuccess = true });
            _matchUseCase.SubmitDepartureResolutionVote(Arg.Any<DepartureResolutionRequest>(), ParticipantUserId)
                .Returns(new DepartureResolutionCommit
                {
                    Rejection = DepartureResolutionRejection.None,
                    ResolutionStatus = MatchDepartureResolutionStatus.ReturnedToLobby,
                    CommittedMatchStateVersion = ReturnedVersion
                });

            DepartureResolutionConfirmation confirmation = _service.SubmitDepartureResolutionVote(
                CreateVoteSubmission(MatchDepartureVoteOption.ReturnToLobby), ParticipantUserId);
            bool matchesExpected = confirmation.CommittedMatchStateVersion == ReturnedVersion &&
                _returnedToLobbyNotified;

            Assert.That(matchesExpected, Is.True);
        }

        [Test]
        public void SubmitDepartureResolutionVote_StateChanged_BroadcastsCommittedVersion()
        {
            _matchUseCase.SubmitDepartureResolutionVote(Arg.Any<DepartureResolutionRequest>(), SecondaryUserId)
                .Returns(new DepartureResolutionCommit
                {
                    Rejection = DepartureResolutionRejection.None,
                    ResolutionStatus = MatchDepartureResolutionStatus.VotingResolution,
                    HasStateChanged = true,
                    CommittedMatchStateVersion = ChangedVersion
                });

            DepartureResolutionConfirmation confirmation = _service.SubmitDepartureResolutionVote(
                CreateVoteSubmission(MatchDepartureVoteOption.RestartMissionWithThreePlayers), SecondaryUserId);
            bool broadcasted = confirmation.CommittedMatchStateVersion == ChangedVersion &&
                _broadcastVersion == ChangedVersion;

            Assert.That(broadcasted, Is.True);
        }

        [Test]
        public void SubmitDepartureResolutionVote_ArgumentException_ThrowsOperationUnavailableMatchFault()
        {
            _matchUseCase.SubmitDepartureResolutionVote(Arg.Any<DepartureResolutionRequest>(), ParticipantUserId)
                .Returns(_ => throw new ArgumentException(ArgumentFailureMessage));

            FaultException<MatchAccessFault> fault = ExceptionCapture.Capture<FaultException<MatchAccessFault>>(
                () => _service.SubmitDepartureResolutionVote(
                    CreateVoteSubmission(MatchDepartureVoteOption.ReturnToLobby), ParticipantUserId));

            Assert.That(fault.Detail.FailureCode,
                Is.EqualTo(nameof(DepartureResolutionFailureReason.OperationUnavailable)));
        }

        [Test]
        public void SubmitDepartureResolutionVote_InvalidOperationException_ThrowsOperationUnavailableMatchFault()
        {
            _matchUseCase.SubmitDepartureResolutionVote(Arg.Any<DepartureResolutionRequest>(), ParticipantUserId)
                .Returns(_ => throw new InvalidOperationException(InvalidOperationFailureMessage));

            FaultException<MatchAccessFault> fault = ExceptionCapture.Capture<FaultException<MatchAccessFault>>(
                () => _service.SubmitDepartureResolutionVote(
                    CreateVoteSubmission(MatchDepartureVoteOption.ReturnToLobby), ParticipantUserId));

            Assert.That(fault.Detail.FailureCode,
                Is.EqualTo(nameof(DepartureResolutionFailureReason.OperationUnavailable)));
        }

        private static DepartureResolutionVoteSubmission CreateVoteSubmission(MatchDepartureVoteOption option)
        {
            return new DepartureResolutionVoteSubmission
            {
                LobbyCode = ValidLobbyCode,
                SelectedOption = option
            };
        }
    }
}
