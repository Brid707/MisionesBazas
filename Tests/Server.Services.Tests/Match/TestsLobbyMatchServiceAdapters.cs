using System;
using System.Security.Cryptography;
using System.ServiceModel;

using Application.Models;
using Application.Ports;
using NSubstitute;
using NUnit.Framework;
using Services.Services;
using Contract = Services.DataContracts;

namespace Server.Services.Tests.Match
{
    [TestFixture]
    public sealed class TestsLobbyMatchServiceAdapters
    {
        private const string LobbyCode = "ADP11";
        private const string OversizedLobbyCode = "ABCDEFGHIJKLMNOPQ";
        private const string FaultMatchUnavailable = "MatchUnavailable";
        private const string FaultInvalidSubmission = "InvalidSubmission";
        private const string MissionEvaluationUnavailableCode = "MissionEvaluationUnavailable";
        private const string OperationUnavailableCode = "OperationUnavailable";
        private const string MissionRetryPreparationUnavailableCode = "MissionRetryPreparationUnavailable";
        private const string FailureDetailMessage = "Simulated adapter failure";

        private const int ParticipantUserId = 101;
        private const int TargetParticipantUserId = 102;
        private const int AttemptId = 2;
        private const int CardId = 7;
        private const int ZeroCount = 0;
        private const int SingleCallCount = 1;
        private const int UndefinedMarkerValue = 99;
        private const long CommittedVersion = 15L;

        private ILobbyUseCase _lobbyUseCase;
        private IMatchUseCase _matchUseCase;
        private int _broadcastCount;
        private int _budgetCheckCount;
        private int _accessCheckCount;

        [SetUp]
        public void SetUp()
        {
            _lobbyUseCase = Substitute.For<ILobbyUseCase>();
            _matchUseCase = Substitute.For<IMatchUseCase>();
            _lobbyUseCase.Match.Returns(_matchUseCase);
            _broadcastCount = ZeroCount;
            _budgetCheckCount = ZeroCount;
            _accessCheckCount = ZeroCount;
        }

        [Test]
        public void GetPlayerMatch_MatchFound_ReturnsMappedContractSnapshot()
        {
            Guid matchId = Guid.NewGuid();
            _matchUseCase.GetPlayerMatch(LobbyCode, ParticipantUserId).Returns(new PlayerMatchSnapshot
            {
                MatchId = matchId,
                MatchStateVersion = CommittedVersion
            });
            LobbyMatchGameplayService service = CreateGameplayService();

            Contract.PlayerMatchSnapshot snapshot = service.GetPlayerMatch(LobbyCode, ParticipantUserId);

            Assert.That(snapshot.MatchId == matchId && snapshot.MatchStateVersion == CommittedVersion &&
                _accessCheckCount == SingleCallCount, Is.True);
        }

        [Test]
        public void GetPlayerMatch_MatchNotFound_ThrowsMatchUnavailableFault()
        {
            _matchUseCase.GetPlayerMatch(LobbyCode, ParticipantUserId).Returns((PlayerMatchSnapshot)null);
            LobbyMatchGameplayService service = CreateGameplayService();

            TestDelegate getSnapshot = () => service.GetPlayerMatch(LobbyCode, ParticipantUserId);

            Assert.That(getSnapshot, Throws.TypeOf<FaultException<Contract.MatchAccessFault>>()
                .With.Property(nameof(FaultException<Contract.MatchAccessFault>.Detail))
                .Property(nameof(Contract.MatchAccessFault.FailureCode)).EqualTo(FaultMatchUnavailable));
        }

        [Test]
        public void PlayCard_NullSubmission_ThrowsInvalidSubmissionFault()
        {
            LobbyMatchGameplayService service = CreateGameplayService();

            TestDelegate playNull = () => service.PlayCard(null, ParticipantUserId);

            Assert.That(playNull, Throws.TypeOf<FaultException<Contract.MatchAccessFault>>()
                .With.Property(nameof(FaultException<Contract.MatchAccessFault>.Detail))
                .Property(nameof(Contract.MatchAccessFault.FailureCode)).EqualTo(FaultInvalidSubmission));
        }

        [Test]
        public void PlayCard_OversizedLobbyCode_ThrowsInvalidSubmissionFault()
        {
            LobbyMatchGameplayService service = CreateGameplayService();
            Contract.CardPlaySubmission submission = new Contract.CardPlaySubmission { LobbyCode = OversizedLobbyCode };

            TestDelegate playOversized = () => service.PlayCard(submission, ParticipantUserId);

            Assert.That(playOversized, Throws.TypeOf<FaultException<Contract.MatchAccessFault>>()
                .With.Property(nameof(FaultException<Contract.MatchAccessFault>.Detail))
                .Property(nameof(Contract.MatchAccessFault.FailureCode)).EqualTo(FaultInvalidSubmission));
        }

        [Test]
        public void PlayCard_AcceptedDecision_BroadcastsStateChangeAndReturnsDecision()
        {
            _matchUseCase.PlayCard(Arg.Any<CardPlaySubmission>(), ParticipantUserId).Returns(new CardPlayDecision
            {
                IsAccepted = true,
                CommittedMatchStateVersion = CommittedVersion
            });
            LobbyMatchGameplayService service = CreateGameplayService();

            Contract.CardPlayDecision decision = service.PlayCard(CreatePlaySubmission(), ParticipantUserId);

            Assert.That(decision.IsAccepted && _broadcastCount == SingleCallCount, Is.True);
        }

        [Test]
        public void PlayCard_RejectedDecision_DoesNotBroadcastStateChange()
        {
            _matchUseCase.PlayCard(Arg.Any<CardPlaySubmission>(), ParticipantUserId).Returns(new CardPlayDecision
            {
                IsAccepted = false,
                RejectionReason = MatchRejectionReason.NotPlayerTurn
            });
            LobbyMatchGameplayService service = CreateGameplayService();

            Contract.CardPlayDecision decision = service.PlayCard(CreatePlaySubmission(), ParticipantUserId);

            Assert.That(!decision.IsAccepted && _broadcastCount == ZeroCount, Is.True);
        }

        [Test]
        public void PlayCard_UseCaseThrowsArgumentException_ThrowsMissionEvaluationUnavailableFault()
        {
            _matchUseCase.PlayCard(Arg.Any<CardPlaySubmission>(), ParticipantUserId)
                .Returns(_ => throw new ArgumentException(FailureDetailMessage));
            LobbyMatchGameplayService service = CreateGameplayService();

            TestDelegate playCard = () => service.PlayCard(CreatePlaySubmission(), ParticipantUserId);

            Assert.That(playCard, Throws.TypeOf<FaultException<Contract.MatchAccessFault>>()
                .With.Property(nameof(FaultException<Contract.MatchAccessFault>.Detail))
                .Property(nameof(Contract.MatchAccessFault.FailureCode)).EqualTo(MissionEvaluationUnavailableCode));
        }

        [Test]
        public void PlayCard_UseCaseThrowsInvalidOperationException_ThrowsMissionEvaluationUnavailableFault()
        {
            _matchUseCase.PlayCard(Arg.Any<CardPlaySubmission>(), ParticipantUserId)
                .Returns(_ => throw new InvalidOperationException(FailureDetailMessage));
            LobbyMatchGameplayService service = CreateGameplayService();

            TestDelegate playCard = () => service.PlayCard(CreatePlaySubmission(), ParticipantUserId);

            Assert.That(playCard, Throws.TypeOf<FaultException<Contract.MatchAccessFault>>()
                .With.Property(nameof(FaultException<Contract.MatchAccessFault>.Detail))
                .Property(nameof(Contract.MatchAccessFault.FailureCode)).EqualTo(MissionEvaluationUnavailableCode));
        }

        [Test]
        public void ProcessObjectiveDraftAction_NullSubmission_ThrowsInvalidSubmissionFault()
        {
            LobbyObjectiveDraftService service = CreateObjectiveDraftService();

            TestDelegate processDraft = () => service.ProcessObjectiveDraftAction(null, ParticipantUserId);

            Assert.That(processDraft, Throws.TypeOf<FaultException<Contract.MatchAccessFault>>()
                .With.Property(nameof(FaultException<Contract.MatchAccessFault>.Detail))
                .Property(nameof(Contract.MatchAccessFault.FailureCode)).EqualTo(FaultInvalidSubmission));
        }

        [Test]
        public void ProcessObjectiveDraftAction_StateChanged_ChecksBudgetAccessAndBroadcasts()
        {
            _matchUseCase.ProcessObjectiveDraftAction(Arg.Any<ObjectiveDraftSubmission>(), ParticipantUserId)
                .Returns(new ObjectiveDraftDecision
                {
                    IsAccepted = true,
                    HasStateChanged = true,
                    CommittedMatchStateVersion = CommittedVersion
                });
            LobbyObjectiveDraftService service = CreateObjectiveDraftService();

            Contract.MissionObjectiveDraftDecision decision = service.ProcessObjectiveDraftAction(
                CreateDraftSubmission(), ParticipantUserId);

            Assert.That(decision.IsAccepted && _budgetCheckCount == SingleCallCount &&
                _accessCheckCount == SingleCallCount && _broadcastCount == SingleCallCount, Is.True);
        }

        [Test]
        public void ProcessObjectiveDraftAction_StateUnchanged_DoesNotBroadcast()
        {
            _matchUseCase.ProcessObjectiveDraftAction(Arg.Any<ObjectiveDraftSubmission>(), ParticipantUserId)
                .Returns(new ObjectiveDraftDecision
                {
                    IsAccepted = false,
                    HasStateChanged = false,
                    RejectionReason = ObjectiveDraftRejectionReason.NotDraftTurn
                });
            LobbyObjectiveDraftService service = CreateObjectiveDraftService();

            Contract.MissionObjectiveDraftDecision decision = service.ProcessObjectiveDraftAction(
                CreateDraftSubmission(), ParticipantUserId);

            Assert.That(!decision.IsAccepted && _broadcastCount == ZeroCount, Is.True);
        }

        [Test]
        public void SubmitRadioCommunication_NullSubmission_ThrowsInvalidSubmissionRadioFault()
        {
            LobbyRadioCommunicationService service = CreateRadioService();

            TestDelegate submitRadio = () => service.SubmitRadioCommunication(null, ParticipantUserId);

            Assert.That(submitRadio, Throws.TypeOf<FaultException<Contract.RadioCommunicationFault>>()
                .With.Property(nameof(FaultException<Contract.RadioCommunicationFault>.Detail))
                .Property(nameof(Contract.RadioCommunicationFault.FailureReason))
                .EqualTo(Contract.RadioCommunicationFailureReason.InvalidSubmission));
        }

        [Test]
        public void SubmitRadioCommunication_UndefinedMarker_ThrowsInvalidSubmissionRadioFault()
        {
            LobbyRadioCommunicationService service = CreateRadioService();
            Contract.RadioCommunicationSubmission submission = CreateRadioSubmission();
            submission.SelectedMarker = (Contract.RadioCommunicationMarker)UndefinedMarkerValue;

            TestDelegate submitRadio = () => service.SubmitRadioCommunication(submission, ParticipantUserId);

            Assert.That(submitRadio, Throws.TypeOf<FaultException<Contract.RadioCommunicationFault>>()
                .With.Property(nameof(FaultException<Contract.RadioCommunicationFault>.Detail))
                .Property(nameof(Contract.RadioCommunicationFault.FailureReason))
                .EqualTo(Contract.RadioCommunicationFailureReason.InvalidSubmission));
        }

        [Test]
        public void SubmitRadioCommunication_RejectedByUseCase_ThrowsMappedRadioFault()
        {
            _matchUseCase.SubmitRadioCommunication(Arg.Any<RadioCommunicationRequest>(), ParticipantUserId)
                .Returns(new RadioCommunicationCommit
                {
                    Rejection = RadioCommunicationRejection.SilencedByCaptain
                });
            LobbyRadioCommunicationService service = CreateRadioService();

            TestDelegate submitRadio = () =>
                service.SubmitRadioCommunication(CreateRadioSubmission(), ParticipantUserId);

            Assert.That(submitRadio, Throws.TypeOf<FaultException<Contract.RadioCommunicationFault>>()
                .With.Property(nameof(FaultException<Contract.RadioCommunicationFault>.Detail))
                .Property(nameof(Contract.RadioCommunicationFault.FailureReason))
                .EqualTo(Contract.RadioCommunicationFailureReason.SilencedByCaptain));
        }

        [Test]
        public void SubmitRadioCommunication_AcceptedWithStateChange_BroadcastsAndReturnsConfirmation()
        {
            Guid submissionId = Guid.NewGuid();
            _matchUseCase.SubmitRadioCommunication(Arg.Any<RadioCommunicationRequest>(), ParticipantUserId)
                .Returns(new RadioCommunicationCommit
                {
                    RadioCommunicationSubmissionId = submissionId,
                    HasStateChanged = true,
                    CommittedMatchStateVersion = CommittedVersion
                });
            LobbyRadioCommunicationService service = CreateRadioService();

            Contract.RadioCommunicationConfirmation confirmation =
                service.SubmitRadioCommunication(CreateRadioSubmission(), ParticipantUserId);

            Assert.That(confirmation.RadioCommunicationSubmissionId == submissionId &&
                confirmation.CommittedMatchStateVersion == CommittedVersion &&
                _broadcastCount == SingleCallCount, Is.True);
        }

        [Test]
        public void SubmitRadioCommunication_UseCaseThrowsInvalidOperation_ThrowsOperationUnavailableFault()
        {
            _matchUseCase.SubmitRadioCommunication(Arg.Any<RadioCommunicationRequest>(), ParticipantUserId)
                .Returns(_ => throw new InvalidOperationException(FailureDetailMessage));
            LobbyRadioCommunicationService service = CreateRadioService();

            TestDelegate submitRadio = () =>
                service.SubmitRadioCommunication(CreateRadioSubmission(), ParticipantUserId);

            Assert.That(submitRadio, Throws.TypeOf<FaultException<Contract.MatchAccessFault>>()
                .With.Property(nameof(FaultException<Contract.MatchAccessFault>.Detail))
                .Property(nameof(Contract.MatchAccessFault.FailureCode)).EqualTo(OperationUnavailableCode));
        }

        [Test]
        public void IdentifyHeartNineOwner_NullSubmission_ThrowsInvalidSubmissionPreparationFault()
        {
            LobbySpecialPreparationService service = CreatePreparationService();

            TestDelegate identifyOwner = () => service.IdentifyHeartNineOwner(null, ParticipantUserId);

            Assert.That(identifyOwner, Throws.TypeOf<FaultException<Contract.MissionPreparationFault>>()
                .With.Property(nameof(FaultException<Contract.MissionPreparationFault>.Detail))
                .Property(nameof(Contract.MissionPreparationFault.FailureReason))
                .EqualTo(Contract.MissionPreparationFailureReason.InvalidSubmission));
        }

        [Test]
        public void AssignMissionTrickDistribution_AcceptedSubmission_BroadcastsAndReturnsConfirmation()
        {
            Guid submissionId = Guid.NewGuid();
            _matchUseCase.ProcessMissionPreparation(Arg.Any<MissionPreparationRequest>(), ParticipantUserId)
                .Returns(new MissionPreparationCommit
                {
                    MissionPreparationSubmissionId = submissionId,
                    HasStateChanged = true,
                    CommittedMatchStateVersion = CommittedVersion
                });
            LobbySpecialPreparationService service = CreatePreparationService();
            Contract.MissionTrickDistributionSubmission submission = new Contract.MissionTrickDistributionSubmission
            {
                LobbyCode = LobbyCode,
                FirstFourTricksWinnerParticipantUserId = ParticipantUserId,
                LastTrickWinnerParticipantUserId = TargetParticipantUserId
            };

            Contract.MissionPreparationConfirmation confirmation =
                service.AssignMissionTrickDistribution(submission, ParticipantUserId);

            Assert.That(confirmation.MissionPreparationSubmissionId == submissionId &&
                _broadcastCount == SingleCallCount, Is.True);
        }

        [Test]
        public void AssignMissionRole_RejectedByUseCase_ThrowsMappedPreparationFault()
        {
            _matchUseCase.ProcessMissionPreparation(Arg.Any<MissionPreparationRequest>(), ParticipantUserId)
                .Returns(new MissionPreparationCommit
                {
                    Rejection = MissionPreparationRejection.CaptainRequired
                });
            LobbySpecialPreparationService service = CreatePreparationService();
            Contract.MissionRoleAssignmentSubmission submission = new Contract.MissionRoleAssignmentSubmission
            {
                LobbyCode = LobbyCode,
                SelectedParticipantUserId = TargetParticipantUserId
            };

            TestDelegate assignRole = () => service.AssignMissionRole(submission, ParticipantUserId);

            Assert.That(assignRole, Throws.TypeOf<FaultException<Contract.MissionPreparationFault>>()
                .With.Property(nameof(FaultException<Contract.MissionPreparationFault>.Detail))
                .Property(nameof(Contract.MissionPreparationFault.FailureReason))
                .EqualTo(Contract.MissionPreparationFailureReason.CaptainRequired));
        }

        [Test]
        public void RespondToBlindObjectives_PendingResponse_ThrowsInvalidSubmissionPreparationFault()
        {
            LobbySpecialPreparationService service = CreatePreparationService();
            Contract.BlindObjectiveResponseSubmission submission = new Contract.BlindObjectiveResponseSubmission
            {
                LobbyCode = LobbyCode,
                Response = Contract.BlindObjectiveResponse.Pending
            };

            TestDelegate respondBlind = () => service.RespondToBlindObjectives(submission, ParticipantUserId);

            Assert.That(respondBlind, Throws.TypeOf<FaultException<Contract.MissionPreparationFault>>()
                .With.Property(nameof(FaultException<Contract.MissionPreparationFault>.Detail))
                .Property(nameof(Contract.MissionPreparationFault.FailureReason))
                .EqualTo(Contract.MissionPreparationFailureReason.InvalidSubmission));
        }

        [Test]
        public void IdentifyHeartNineOwner_UseCaseThrowsArgumentException_ThrowsOperationUnavailableFault()
        {
            _matchUseCase.ProcessMissionPreparation(Arg.Any<MissionPreparationRequest>(), ParticipantUserId)
                .Returns(_ => throw new ArgumentException(FailureDetailMessage));
            LobbySpecialPreparationService service = CreatePreparationService();
            Contract.HeartNineIdentificationSubmission submission = new Contract.HeartNineIdentificationSubmission
            {
                LobbyCode = LobbyCode
            };

            TestDelegate identifyOwner = () => service.IdentifyHeartNineOwner(submission, ParticipantUserId);

            Assert.That(identifyOwner, Throws.TypeOf<FaultException<Contract.MatchAccessFault>>()
                .With.Property(nameof(FaultException<Contract.MatchAccessFault>.Detail))
                .Property(nameof(Contract.MatchAccessFault.FailureCode)).EqualTo(OperationUnavailableCode));
        }

        [Test]
        public void ConfirmMissionRetry_NullSubmission_ThrowsInvalidSubmissionFault()
        {
            LobbyMissionRetryService service = CreateRetryService();

            TestDelegate confirmRetry = () => service.ConfirmMissionRetry(null, ParticipantUserId);

            Assert.That(confirmRetry, Throws.TypeOf<FaultException<Contract.MatchAccessFault>>()
                .With.Property(nameof(FaultException<Contract.MatchAccessFault>.Detail))
                .Property(nameof(Contract.MatchAccessFault.FailureCode)).EqualTo(FaultInvalidSubmission));
        }

        [Test]
        public void ConfirmMissionRetry_StateChanged_BroadcastsAndReturnsMappedDecision()
        {
            _matchUseCase.ConfirmMissionRetry(Arg.Any<MissionRetryRequest>(), ParticipantUserId)
                .Returns(new MissionRetryConfirmation
                {
                    HasStateChanged = true,
                    CommittedMatchStateVersion = CommittedVersion,
                    CurrentMissionAttemptId = AttemptId,
                    RejectionReason = MissionRetryRejectionReason.RetryUnavailable
                });
            LobbyMissionRetryService service = CreateRetryService();

            Contract.MissionRetryDecision decision =
                service.ConfirmMissionRetry(CreateRetrySubmission(), ParticipantUserId);

            Assert.That(decision.RejectionReason == Contract.MissionRetryRejectionReason.RetryUnavailable &&
                _broadcastCount == SingleCallCount, Is.True);
        }

        [Test]
        public void ConfirmMissionRetry_UseCaseThrowsCryptographicException_ThrowsRetryPreparationUnavailableFault()
        {
            _matchUseCase.ConfirmMissionRetry(Arg.Any<MissionRetryRequest>(), ParticipantUserId)
                .Returns(_ => throw new CryptographicException(FailureDetailMessage));
            LobbyMissionRetryService service = CreateRetryService();

            TestDelegate confirmRetry = () => service.ConfirmMissionRetry(CreateRetrySubmission(), ParticipantUserId);

            Assert.That(confirmRetry, Throws.TypeOf<FaultException<Contract.MatchAccessFault>>()
                .With.Property(nameof(FaultException<Contract.MatchAccessFault>.Detail))
                .Property(nameof(Contract.MatchAccessFault.FailureCode))
                .EqualTo(MissionRetryPreparationUnavailableCode));
        }

        private LobbyMatchGameplayService CreateGameplayService()
        {
            return new LobbyMatchGameplayService(_lobbyUseCase, (_, __) => _broadcastCount++,
                (_, __) => _accessCheckCount++);
        }

        private LobbyObjectiveDraftService CreateObjectiveDraftService()
        {
            return new LobbyObjectiveDraftService(_lobbyUseCase, (_, __) => _broadcastCount++,
                () => _budgetCheckCount++, (_, __) => _accessCheckCount++);
        }

        private LobbyRadioCommunicationService CreateRadioService()
        {
            return new LobbyRadioCommunicationService(_lobbyUseCase, (_, __) => _broadcastCount++,
                () => _budgetCheckCount++, (_, __) => _accessCheckCount++);
        }

        private LobbySpecialPreparationService CreatePreparationService()
        {
            return new LobbySpecialPreparationService(_lobbyUseCase, (_, __) => _broadcastCount++,
                () => _budgetCheckCount++, (_, __) => _accessCheckCount++);
        }

        private LobbyMissionRetryService CreateRetryService()
        {
            return new LobbyMissionRetryService(_lobbyUseCase, (_, __) => _broadcastCount++,
                () => _budgetCheckCount++, (_, __) => _accessCheckCount++);
        }

        private static Contract.CardPlaySubmission CreatePlaySubmission()
        {
            return new Contract.CardPlaySubmission
            {
                LobbyCode = LobbyCode,
                MissionAttemptId = AttemptId,
                CardId = CardId
            };
        }

        private static Contract.MissionObjectiveDraftSubmission CreateDraftSubmission()
        {
            return new Contract.MissionObjectiveDraftSubmission
            {
                LobbyCode = LobbyCode,
                MissionAttemptId = AttemptId,
                ObjectiveDraftAction = Contract.MissionObjectiveDraftAction.Pass
            };
        }

        private static Contract.RadioCommunicationSubmission CreateRadioSubmission()
        {
            return new Contract.RadioCommunicationSubmission
            {
                LobbyCode = LobbyCode,
                MissionAttemptId = AttemptId,
                CardId = CardId,
                SelectedMarker = Contract.RadioCommunicationMarker.Highest
            };
        }

        private static Contract.MissionRetrySubmission CreateRetrySubmission()
        {
            return new Contract.MissionRetrySubmission
            {
                LobbyCode = LobbyCode,
                MissionAttemptId = AttemptId
            };
        }
    }
}
