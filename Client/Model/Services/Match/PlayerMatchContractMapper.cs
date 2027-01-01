using System.Collections.Generic;
using System.Linq;
using MatchCardPlayContract = Model.GameServices.MatchCardPlay;
using MatchReconnectionSnapshotContract = Model.GameServices.MatchReconnectionSnapshot;
using MissionConditionProgressSnapshotContract = Model.GameServices.MissionConditionProgressSnapshot;
using MissionEvaluationSnapshotContract = Model.GameServices.MissionEvaluationSnapshot;
using MissionTransitionSnapshotContract = Model.GameServices.MissionTransitionSnapshot;
using PlayerCapturedCardsSnapshotContract = Model.GameServices.PlayerCapturedCardsSnapshot;
using PlayerMatchSnapshotContract = Model.GameServices.PlayerMatchSnapshot;

namespace Model.Services
{
    /// <summary>Translates the match state contract to its client model.</summary>
    internal static class PlayerMatchContractMapper
    {
        public static PlayerMatchSnapshot MapMatch(PlayerMatchSnapshotContract match)
        {
            PlayerMatchSnapshot mappedMatch = null;
            if (match != null)
            {
                mappedMatch = new PlayerMatchSnapshot
                {
                    MatchId = match.MatchId,
                    MatchStateVersion = match.MatchStateVersion,
                    OwnHandCardIds = match.OwnHandCardIds,
                    ParticipantUserIds = match.ParticipantUserIds,
                    RemainingHandCardCounts = match.RemainingHandCardCounts,
                    CurrentTurnPlayerUserId = match.CurrentTurnPlayerUserId,
                    MissionCaptainUserId = match.MissionCaptainUserId,
                    CurrentTrickNumber = match.CurrentTrickNumber,
                    MaximumMissionTrickCount = match.MaximumMissionTrickCount,
                    IsDealCompleted = match.IsDealCompleted,
                    CurrentTrickCardPlays = MapCardPlays(match.CurrentTrickCardPlays),
                    LastCompletedTrickCardPlays = MapCardPlays(match.LastCompletedTrickCardPlays),
                    LastTrickWinnerUserId = match.LastTrickWinnerUserId,
                    CapturedCardsByPlayer = MapCapturedCards(match.CapturedCardsByPlayer),
                    MissionPreparation = MissionPreparationContractMapper.MapPreparation(match.MissionPreparation),
                    MissionEvaluation = MapEvaluation(match.MissionEvaluation),
                    MissionTransition = MapTransition(match.MissionTransition),
                    RadioCommunications = RadioCommunicationContractMapper.MapCommunications(match.RadioCommunications),
                    RadioMode = ContractEnumMapper.Map(match.RadioMode, RadioCommunicationMode.Standard),
                    MissionConditionProgress = MapConditionProgress(match.MissionConditionProgress),
                    OwnRadioAvailability = RadioCommunicationContractMapper.MapAvailability(match.OwnRadioAvailability),
                    DistressSignal = DistressSignalContractMapper.MapDistressSignal(match.DistressSignal),
                    DepartureResolution = MatchDepartureContractMapper.MapResolution(match.DepartureResolution),
                    Reconnection = MapReconnection(match.Reconnection)
                };
            }
            return mappedMatch;
        }

        private static MatchCardPlay[] MapCardPlays(IEnumerable<MatchCardPlayContract> cardPlays)
        {
            return cardPlays?.Where(cardPlay => cardPlay != null).Select(MapCardPlay).ToArray();
        }

        private static MatchCardPlay MapCardPlay(MatchCardPlayContract cardPlay)
        {
            return new MatchCardPlay
            {
                PlayerUserId = cardPlay.PlayerUserId,
                CardId = cardPlay.CardId
            };
        }

        private static PlayerCapturedCardsSnapshot[] MapCapturedCards(
            IEnumerable<PlayerCapturedCardsSnapshotContract> capturedCards)
        {
            return capturedCards?.Where(playerCards => playerCards != null).Select(MapPlayerCards).ToArray();
        }

        private static PlayerCapturedCardsSnapshot MapPlayerCards(PlayerCapturedCardsSnapshotContract playerCards)
        {
            return new PlayerCapturedCardsSnapshot
            {
                PlayerUserId = playerCards.PlayerUserId,
                WonTrickCount = playerCards.WonTrickCount,
                WonCardIds = playerCards.WonCardIds
            };
        }

        private static MissionEvaluationSnapshot MapEvaluation(MissionEvaluationSnapshotContract evaluation)
        {
            MissionEvaluationSnapshot mappedEvaluation = null;
            if (evaluation != null)
            {
                mappedEvaluation = new MissionEvaluationSnapshot
                {
                    MissionAttemptId = evaluation.MissionAttemptId,
                    MissionAttemptStatus = ContractEnumMapper.Map(evaluation.MissionAttemptStatus,
                        MissionAttemptEvaluationStatus.NotEvaluated),
                    MissionFailureReason = ContractEnumMapper.Map(evaluation.MissionFailureReason,
                        MissionEvaluationFailureReason.None),
                    EarnedXp = evaluation.EarnedXp,
                    HasExperienceStorageIssue = evaluation.HasExperienceStorageIssue
                };
            }
            return mappedEvaluation;
        }

        private static MissionTransitionSnapshot MapTransition(MissionTransitionSnapshotContract transition)
        {
            MissionTransitionSnapshot mappedTransition = null;
            if (transition != null)
            {
                mappedTransition = new MissionTransitionSnapshot
                {
                    MissionAttemptId = transition.MissionAttemptId,
                    AttemptNumber = transition.AttemptNumber,
                    Status = ContractEnumMapper.Map(transition.Status, MissionTransitionStatus.Inactive),
                    Kind = ContractEnumMapper.Map(transition.Kind, MissionTransitionKind.None),
                    RemainingDelayMilliseconds = transition.RemainingDelayMilliseconds,
                    TargetMissionCount = transition.TargetMissionCount
                };
            }
            return mappedTransition;
        }

        private static MissionConditionProgressSnapshot MapConditionProgress(
            MissionConditionProgressSnapshotContract progress)
        {
            MissionConditionProgressSnapshot mappedProgress = null;
            if (progress != null)
            {
                mappedProgress = new MissionConditionProgressSnapshot
                {
                    CapturedHeartCardCount = progress.CapturedHeartCardCount
                };
            }
            return mappedProgress;
        }

        private static MatchReconnectionSnapshot MapReconnection(MatchReconnectionSnapshotContract reconnection)
        {
            MatchReconnectionSnapshot mappedReconnection = null;
            if (reconnection != null)
            {
                mappedReconnection = new MatchReconnectionSnapshot
                {
                    IsWaitingForReconnection = reconnection.IsWaitingForReconnection,
                    DisconnectedUserIds = reconnection.DisconnectedUserIds,
                    RemainingGraceSeconds = reconnection.RemainingGraceSeconds
                };
            }
            return mappedReconnection;
        }
    }
}
