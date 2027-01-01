using System;
using Model.Services;
using NUnit.Framework;
using DistressSignalSnapshotContract = Model.GameServices.DistressSignalSnapshot;
using MatchCardPlayContract = Model.GameServices.MatchCardPlay;
using MatchDepartureResolutionSnapshotContract = Model.GameServices.MatchDepartureResolutionSnapshot;
using MatchReconnectionSnapshotContract = Model.GameServices.MatchReconnectionSnapshot;
using MissionAttemptEvaluationStatusContract = Model.GameServices.MissionAttemptEvaluationStatus;
using MissionConditionProgressSnapshotContract = Model.GameServices.MissionConditionProgressSnapshot;
using MissionEvaluationFailureReasonContract = Model.GameServices.MissionEvaluationFailureReason;
using MissionEvaluationSnapshotContract = Model.GameServices.MissionEvaluationSnapshot;
using MissionTransitionKindContract = Model.GameServices.MissionTransitionKind;
using MissionTransitionSnapshotContract = Model.GameServices.MissionTransitionSnapshot;
using MissionTransitionStatusContract = Model.GameServices.MissionTransitionStatus;
using PlayerCapturedCardsSnapshotContract = Model.GameServices.PlayerCapturedCardsSnapshot;
using PlayerMatchSnapshotContract = Model.GameServices.PlayerMatchSnapshot;
using PlayerMissionPreparationSnapshotContract = Model.GameServices.PlayerMissionPreparationSnapshot;
using PlayerRadioCommunicationSnapshotContract = Model.GameServices.PlayerRadioCommunicationSnapshot;
using RadioAvailabilitySnapshotContract = Model.GameServices.RadioAvailabilitySnapshot;
using RadioCommunicationModeContract = Model.GameServices.RadioCommunicationMode;

namespace Client.Model.Tests.Match
{
    [TestFixture]
    public sealed class TestsPlayerMatchContractMapper
    {
        private const int UnknownValue = int.MaxValue;
        private const long MatchStateVersion = 102;
        private const int CurrentTurnPlayerUserId = 106;
        private const int MissionCaptainUserId = 107;
        private const int CurrentTrickNumber = 108;
        private const int MaximumMissionTrickCount = 109;
        private const int LastTrickWinnerUserId = 110;
        private const int PlayerUserId = 111;
        private const int CardId = 112;
        private const int WonTrickCount = 113;
        private const int MissionAttemptId = 115;
        private const int EarnedXp = 116;
        private const int AttemptNumber = 117;
        private const int RemainingDelayMilliseconds = 118;
        private const int TargetMissionCount = 119;
        private const int CapturedHeartCardCount = 120;
        private const int RemainingGraceSeconds = 122;

        private static readonly Guid MatchId = new Guid("5f1c4f0e-6f0b-4a53-9f0e-000000000001");
        private static readonly int[] OwnHandCardIds = { 30, 31 };
        private static readonly int[] ParticipantUserIds = { 40, 41 };
        private static readonly int[] RemainingHandCardCounts = { 50, 51 };
        private static readonly int[] WonCardIds = { 140, 141 };
        private static readonly int[] DisconnectedUserIds = { 210, 211 };

        [Test]
        public void MapMatch_MissingMatch_ReturnsNull()
        {
            PlayerMatchSnapshot match = PlayerMatchContractMapper.MapMatch(null);

            Assert.That(match, Is.Null);
        }

        [Test]
        public void MapMatch_ConfirmedMatch_PreservesData()
        {
            var contract = new PlayerMatchSnapshotContract
            {
                MatchId = MatchId,
                MatchStateVersion = MatchStateVersion,
                OwnHandCardIds = OwnHandCardIds,
                ParticipantUserIds = ParticipantUserIds,
                RemainingHandCardCounts = RemainingHandCardCounts,
                CurrentTurnPlayerUserId = CurrentTurnPlayerUserId,
                MissionCaptainUserId = MissionCaptainUserId,
                CurrentTrickNumber = CurrentTrickNumber,
                MaximumMissionTrickCount = MaximumMissionTrickCount,
                IsDealCompleted = true,
                LastTrickWinnerUserId = LastTrickWinnerUserId,
                RadioMode = RadioCommunicationModeContract.Interference
            };

            PlayerMatchSnapshot match = PlayerMatchContractMapper.MapMatch(contract);

            Assert.That(new object[] { match.MatchId, match.MatchStateVersion, match.OwnHandCardIds,
                match.ParticipantUserIds, match.RemainingHandCardCounts, match.CurrentTurnPlayerUserId,
                match.MissionCaptainUserId, match.CurrentTrickNumber, match.MaximumMissionTrickCount,
                match.IsDealCompleted, match.LastTrickWinnerUserId, match.RadioMode }, Is.EqualTo(new object[] {
                MatchId, MatchStateVersion, OwnHandCardIds, ParticipantUserIds, RemainingHandCardCounts,
                CurrentTurnPlayerUserId, MissionCaptainUserId, CurrentTrickNumber, MaximumMissionTrickCount, true,
                LastTrickWinnerUserId, RadioCommunicationMode.Interference }));
        }

        [Test]
        public void MapMatch_WithoutDetails_KeepsDetailsMissing()
        {
            PlayerMatchSnapshot match = PlayerMatchContractMapper.MapMatch(new PlayerMatchSnapshotContract());

            Assert.That(new object[] { match.CurrentTrickCardPlays, match.LastCompletedTrickCardPlays,
                match.CapturedCardsByPlayer, match.MissionPreparation, match.MissionEvaluation,
                match.MissionTransition, match.RadioCommunications, match.MissionConditionProgress,
                match.OwnRadioAvailability, match.DistressSignal, match.DepartureResolution, match.Reconnection },
                Is.All.Null);
        }

        [Test]
        public void MapMatch_ParticipantDetails_IncludesEveryDetail()
        {
            var contract = new PlayerMatchSnapshotContract
            {
                MissionPreparation = new PlayerMissionPreparationSnapshotContract(),
                RadioCommunications = new PlayerRadioCommunicationSnapshotContract[0],
                OwnRadioAvailability = new RadioAvailabilitySnapshotContract(),
                DistressSignal = new DistressSignalSnapshotContract(),
                DepartureResolution = new MatchDepartureResolutionSnapshotContract()
            };

            PlayerMatchSnapshot match = PlayerMatchContractMapper.MapMatch(contract);

            Assert.That(new object[] { match.MissionPreparation, match.RadioCommunications,
                match.OwnRadioAvailability, match.DistressSignal, match.DepartureResolution }, Has.None.Null);
        }

        [Test]
        public void MapMatch_CurrentTrickWithMissingEntry_KeepsOnlyCardPlays()
        {
            var contract = new PlayerMatchSnapshotContract { CurrentTrickCardPlays = new[] { null, CreateCardPlay() } };

            PlayerMatchSnapshot match = PlayerMatchContractMapper.MapMatch(contract);

            Assert.That(match.CurrentTrickCardPlays, Has.One.Matches<MatchCardPlay>(IsExpectedCardPlay));
        }

        [Test]
        public void MapMatch_LastTrickWithMissingEntry_KeepsOnlyCardPlays()
        {
            var contract = new PlayerMatchSnapshotContract
            {
                LastCompletedTrickCardPlays = new[] { null, CreateCardPlay() }
            };

            PlayerMatchSnapshot match = PlayerMatchContractMapper.MapMatch(contract);

            Assert.That(match.LastCompletedTrickCardPlays, Has.One.Matches<MatchCardPlay>(IsExpectedCardPlay));
        }

        [Test]
        public void MapMatch_CapturedCardsWithMissingEntry_KeepsOnlyPlayerCards()
        {
            var playerCards = new PlayerCapturedCardsSnapshotContract
            {
                PlayerUserId = PlayerUserId,
                WonTrickCount = WonTrickCount,
                WonCardIds = WonCardIds
            };
            var contract = new PlayerMatchSnapshotContract { CapturedCardsByPlayer = new[] { null, playerCards } };

            PlayerMatchSnapshot match = PlayerMatchContractMapper.MapMatch(contract);

            Assert.That(match.CapturedCardsByPlayer,
                Has.One.Matches<PlayerCapturedCardsSnapshot>(AreExpectedPlayerCards));
        }

        [Test]
        public void MapMatch_FinishedAttempt_PreservesEvaluation()
        {
            var contract = new MissionEvaluationSnapshotContract
            {
                MissionAttemptId = MissionAttemptId,
                MissionAttemptStatus = MissionAttemptEvaluationStatusContract.InProgress,
                MissionFailureReason = MissionEvaluationFailureReasonContract.ObjectiveCapturedByWrongSeat,
                EarnedXp = EarnedXp
            };
            var match = new PlayerMatchSnapshotContract { MissionEvaluation = contract };

            MissionEvaluationSnapshot evaluation = PlayerMatchContractMapper.MapMatch(match).MissionEvaluation;

            Assert.That(new object[] { evaluation.MissionAttemptId, evaluation.MissionAttemptStatus,
                evaluation.MissionFailureReason, evaluation.EarnedXp }, Is.EqualTo(new object[] { MissionAttemptId,
                MissionAttemptEvaluationStatus.InProgress, MissionEvaluationFailureReason.ObjectiveCapturedByWrongSeat,
                EarnedXp }));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void MapMatch_FinishedAttempt_PreservesExperienceStorageIssue(bool hasStorageIssue)
        {
            var match = new PlayerMatchSnapshotContract
            {
                MissionEvaluation = new MissionEvaluationSnapshotContract
                {
                    HasExperienceStorageIssue = hasStorageIssue
                }
            };

            MissionEvaluationSnapshot evaluation = PlayerMatchContractMapper.MapMatch(match).MissionEvaluation;

            Assert.That(evaluation.HasExperienceStorageIssue, Is.EqualTo(hasStorageIssue));
        }

        [Test]
        public void MapMatch_ScheduledTransition_PreservesTransition()
        {
            var contract = new MissionTransitionSnapshotContract
            {
                MissionAttemptId = MissionAttemptId,
                AttemptNumber = AttemptNumber,
                Status = MissionTransitionStatusContract.WaitingForParticipants,
                Kind = MissionTransitionKindContract.RetryCurrentMission,
                RemainingDelayMilliseconds = RemainingDelayMilliseconds,
                TargetMissionCount = TargetMissionCount
            };
            var match = new PlayerMatchSnapshotContract { MissionTransition = contract };

            MissionTransitionSnapshot transition = PlayerMatchContractMapper.MapMatch(match).MissionTransition;

            Assert.That(new object[] { transition.MissionAttemptId, transition.AttemptNumber, transition.Status,
                transition.Kind, transition.RemainingDelayMilliseconds, transition.TargetMissionCount },
                Is.EqualTo(new object[] { MissionAttemptId, AttemptNumber,
                MissionTransitionStatus.WaitingForParticipants, MissionTransitionKind.RetryCurrentMission,
                RemainingDelayMilliseconds, TargetMissionCount }));
        }

        [Test]
        public void MapMatch_ConditionProgress_PreservesProgress()
        {
            var contract = new MissionConditionProgressSnapshotContract
            {
                CapturedHeartCardCount = CapturedHeartCardCount
            };
            var match = new PlayerMatchSnapshotContract { MissionConditionProgress = contract };

            MissionConditionProgressSnapshot progress =
                PlayerMatchContractMapper.MapMatch(match).MissionConditionProgress;

            Assert.That(progress.CapturedHeartCardCount, Is.EqualTo(CapturedHeartCardCount));
        }

        [Test]
        public void MapMatch_WaitingForReconnection_PreservesReconnection()
        {
            var contract = new MatchReconnectionSnapshotContract
            {
                IsWaitingForReconnection = true,
                DisconnectedUserIds = DisconnectedUserIds,
                RemainingGraceSeconds = RemainingGraceSeconds
            };
            var match = new PlayerMatchSnapshotContract { Reconnection = contract };

            MatchReconnectionSnapshot reconnection = PlayerMatchContractMapper.MapMatch(match).Reconnection;

            Assert.That(new object[] { reconnection.IsWaitingForReconnection, reconnection.DisconnectedUserIds,
                reconnection.RemainingGraceSeconds }, Is.EqualTo(new object[] { true, DisconnectedUserIds,
                RemainingGraceSeconds }));
        }

        [Test]
        public void MapMatch_UnknownRadioMode_UsesStandardMode()
        {
            var contract = new PlayerMatchSnapshotContract { RadioMode = (RadioCommunicationModeContract)UnknownValue };

            PlayerMatchSnapshot match = PlayerMatchContractMapper.MapMatch(contract);

            Assert.That(match.RadioMode, Is.EqualTo(RadioCommunicationMode.Standard));
        }

        [Test]
        public void MapMatch_UnknownEvaluationValues_ReportsNoEvaluation()
        {
            var contract = new MissionEvaluationSnapshotContract
            {
                MissionAttemptStatus = (MissionAttemptEvaluationStatusContract)UnknownValue,
                MissionFailureReason = (MissionEvaluationFailureReasonContract)UnknownValue
            };
            var match = new PlayerMatchSnapshotContract { MissionEvaluation = contract };

            MissionEvaluationSnapshot evaluation = PlayerMatchContractMapper.MapMatch(match).MissionEvaluation;

            Assert.That(new object[] { evaluation.MissionAttemptStatus, evaluation.MissionFailureReason },
                Is.EqualTo(new object[]
                {
                    MissionAttemptEvaluationStatus.NotEvaluated, MissionEvaluationFailureReason.None
                }));
        }

        [Test]
        public void MapMatch_UnknownTransitionValues_ReportsNoTransition()
        {
            var contract = new MissionTransitionSnapshotContract
            {
                Status = (MissionTransitionStatusContract)UnknownValue,
                Kind = (MissionTransitionKindContract)UnknownValue
            };
            var match = new PlayerMatchSnapshotContract { MissionTransition = contract };

            MissionTransitionSnapshot transition = PlayerMatchContractMapper.MapMatch(match).MissionTransition;

            Assert.That(new object[] { transition.Status, transition.Kind },
                Is.EqualTo(new object[] { MissionTransitionStatus.Inactive, MissionTransitionKind.None }));
        }

        private static MatchCardPlayContract CreateCardPlay()
        {
            return new MatchCardPlayContract { PlayerUserId = PlayerUserId, CardId = CardId };
        }

        private static bool IsExpectedCardPlay(MatchCardPlay cardPlay)
        {
            return cardPlay.PlayerUserId == PlayerUserId && cardPlay.CardId == CardId;
        }

        private static bool AreExpectedPlayerCards(PlayerCapturedCardsSnapshot playerCards)
        {
            return playerCards.PlayerUserId == PlayerUserId && playerCards.WonTrickCount == WonTrickCount &&
                playerCards.WonCardIds == WonCardIds;
        }
    }
}
