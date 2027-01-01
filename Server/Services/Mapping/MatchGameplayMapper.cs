using System.Linq;
using AppModels = Application.Models;
using Contract = Services.DataContracts;

namespace Services.Mapping
{
    /// <summary>Translates pure application match snapshots and plays into WCF data contracts.</summary>
    internal static class MatchGameplayMapper
    {
        internal static AppModels.CardPlaySubmission MapCardPlaySubmission(Contract.CardPlaySubmission submission)
        {
            AppModels.CardPlaySubmission mapped = null;

            if (submission != null)
            {
                mapped = new AppModels.CardPlaySubmission
                {
                    MissionAttemptId = submission.MissionAttemptId,
                    LobbyCode = submission.LobbyCode,
                    MatchId = submission.MatchId,
                    CardPlaySubmissionId = submission.CardPlaySubmissionId,
                    ExpectedMatchStateVersion = submission.ExpectedMatchStateVersion,
                    CardId = submission.CardId
                };
            }

            return mapped;
        }

        internal static Contract.CardPlayDecision MapCardPlayDecision(AppModels.CardPlayDecision decision)
        {
            Contract.CardPlayDecision mapped = null;
            if (decision != null)
            {
                mapped = new Contract.CardPlayDecision
                {
                    CardPlaySubmissionId = decision.CardPlaySubmissionId,
                    IsAccepted = decision.IsAccepted,
                    RejectionReason = MatchGameplayContractEnumMapper.MapMatchRejectionReason(decision.RejectionReason),
                    CommittedMatchStateVersion = decision.CommittedMatchStateVersion
                };
            }

            return mapped;
        }

        internal static Contract.PlayerMatchSnapshot MapSnapshot(AppModels.PlayerMatchSnapshot snapshot)
        {
            Contract.PlayerMatchSnapshot mapped = null;

            if (snapshot != null)
            {
                mapped = new Contract.PlayerMatchSnapshot
                {
                    MatchId = snapshot.MatchId,
                    MatchStateVersion = snapshot.MatchStateVersion,
                    OwnHandCardIds = snapshot.OwnHandCardIds,
                    ParticipantUserIds = snapshot.ParticipantUserIds,
                    RemainingHandCardCounts = snapshot.RemainingHandCardCounts,
                    CurrentTurnPlayerUserId = snapshot.CurrentTurnPlayerUserId,
                    MissionCaptainUserId = snapshot.MissionCaptainUserId,
                    CurrentTrickNumber = snapshot.CurrentTrickNumber,
                    MaximumMissionTrickCount = snapshot.MaximumMissionTrickCount,
                    IsDealCompleted = snapshot.IsDealCompleted,
                    CurrentTrickCardPlays = snapshot.CurrentTrickCardPlays?.Select(MapMatchCardPlay).ToArray(),
                    LastCompletedTrickCardPlays = snapshot.LastCompletedTrickCardPlays?.Select(MapMatchCardPlay)
                        .ToArray(),
                    LastTrickWinnerUserId = snapshot.LastTrickWinnerUserId,
                    MissionPreparation = MapPreparation(snapshot.MissionPreparation),
                    CapturedCardsByPlayer = snapshot.CapturedCardsByPlayer?.Select(MapCapturedCards).ToArray(),
                    MissionEvaluation = MapEvaluation(snapshot.MissionEvaluation),
                    MissionRetry = MapRetry(snapshot.MissionRetry),
                    MissionTransition = MapTransition(snapshot.MissionTransition),
                    RadioCommunications = snapshot.RadioCommunications?.Select(MapRadioCommunication).ToArray(),
                    RadioMode = MatchGameplayContractEnumMapper.MapRadioCommunicationMode(snapshot.RadioMode),
                    MissionConditionProgress = MapConditionProgress(snapshot.MissionConditionProgress),
                    OwnRadioAvailability = MapRadioAvailability(snapshot.OwnRadioAvailability),
                    DistressSignal = MapDistressSignal(snapshot.DistressSignal),
                    DepartureResolution = DepartureResolutionMapper.MapSnapshot(snapshot.DepartureResolution),
                    Reconnection = DepartureResolutionMapper.MapReconnectionSnapshot(snapshot.Reconnection)
                };
            }

            return mapped;
        }

        private static Contract.MatchCardPlay MapMatchCardPlay(AppModels.MatchCardPlay play)
        {
            return new Contract.MatchCardPlay
            {
                PlayerUserId = play.PlayerUserId,
                CardId = play.CardId
            };
        }

        private static Contract.PlayerCapturedCardsSnapshot MapCapturedCards(
            AppModels.PlayerCapturedCardsSnapshot captured)
        {
            return new Contract.PlayerCapturedCardsSnapshot
            {
                PlayerUserId = captured.PlayerUserId,
                WonTrickCount = captured.WonTrickCount,
                WonCardIds = captured.WonCardIds
            };
        }

        private static Contract.PlayerMissionPreparationSnapshot MapPreparation(
            AppModels.PlayerMissionPreparationSnapshot preparation)
        {
            Contract.PlayerMissionPreparationSnapshot mapped = null;
            if (preparation != null)
            {
                mapped = new Contract.PlayerMissionPreparationSnapshot
                {
                    AvailableObjectiveDraftSubmissionId = preparation.AvailableObjectiveDraftSubmissionId,
                    MissionAttemptId = preparation.MissionAttemptId,
                    MissionNumber = preparation.MissionNumber,
                    IsPreparationComplete = preparation.IsPreparationComplete,
                    CurrentObjectiveDraftPlayerUserId = preparation.CurrentObjectiveDraftPlayerUserId,
                    Objectives = preparation.Objectives?.Select(MapObjective).ToArray(),
                    Stage = MatchGameplayContractEnumMapper.MapMissionPreparationStage(preparation.Stage),
                    MissionPreparationStageId = preparation.MissionPreparationStageId,
                    EligibleRoleParticipantUserIds = preparation.EligibleRoleParticipantUserIds,
                    CanRespondToBlindObjectives = preparation.CanRespondToBlindObjectives,
                    BlindObjectiveResponses = preparation.BlindObjectiveResponses?.Select(MapBlindResponse).ToArray(),
                    SilencedParticipantUserId = preparation.SilencedParticipantUserId,
                    SoleObjectiveAssigneeUserId = preparation.SoleObjectiveAssigneeUserId,
                    SingleTrickWinnerParticipantUserId = preparation.SingleTrickWinnerParticipantUserId,
                    FirstAndLastTrickWinnerParticipantUserId = preparation.FirstAndLastTrickWinnerParticipantUserId,
                    FirstFourTricksWinnerParticipantUserId = preparation.FirstFourTricksWinnerParticipantUserId,
                    LastTrickWinnerParticipantUserId = preparation.LastTrickWinnerParticipantUserId,
                    HeartNineOwnerParticipantUserId = preparation.HeartNineOwnerParticipantUserId,
                    RequiredHeartCaptureParticipantUserId = preparation.RequiredHeartCaptureParticipantUserId,
                    CanIdentifyHeartNineOwnership = preparation.CanIdentifyHeartNineOwnership
                };
            }

            return mapped;
        }

        private static Contract.MissionObjectiveSnapshot MapObjective(AppModels.MissionObjectiveSnapshot objective)
        {
            return new Contract.MissionObjectiveSnapshot
            {
                MissionObjectiveId = objective.MissionObjectiveId,
                CardId = objective.CardId,
                Token = MatchGameplayContractEnumMapper.MapMissionObjectiveToken(objective.Token),
                AssignedPlayerUserId = objective.AssignedPlayerUserId,
                IsRevealed = objective.IsRevealed,
                Status = MissionEvaluationContractMapper.MapObjectiveStatus(objective.Status),
                CompletedAtTrickNumber = objective.CompletedAtTrickNumber
            };
        }

        private static Contract.BlindObjectiveParticipantSnapshot MapBlindResponse(
            AppModels.BlindObjectiveParticipantSnapshot participant)
        {
            return new Contract.BlindObjectiveParticipantSnapshot
            {
                ParticipantUserId = participant.ParticipantUserId,
                Response = MatchGameplayContractEnumMapper.MapBlindObjectiveResponse(participant.Response)
            };
        }

        private static Contract.MissionEvaluationSnapshot MapEvaluation(AppModels.MissionEvaluationSnapshot evaluation)
        {
            Contract.MissionEvaluationSnapshot mappedEvaluation = null;
            if (evaluation != null)
            {
                mappedEvaluation = new Contract.MissionEvaluationSnapshot
                {
                    MissionAttemptId = evaluation.MissionAttemptId,
                    LastEvaluatedTrickNumber = evaluation.LastEvaluatedTrickNumber,
                    MissionAttemptStatus = MissionEvaluationContractMapper.MapAttemptStatus(
                        evaluation.MissionAttemptStatus),
                    MissionFailureReason = MissionEvaluationContractMapper.MapFailureReason(
                        evaluation.MissionFailureReason),
                    EarnedXp = evaluation.EarnedXp,
                    HasExperienceStorageIssue = evaluation.HasExperienceStorageIssue
                };
            }

            return mappedEvaluation;
        }

        private static Contract.MissionRetrySnapshot MapRetry(AppModels.MissionRetrySnapshot retry)
        {
            Contract.MissionRetrySnapshot mapped = null;
            if (retry != null)
            {
                mapped = new Contract.MissionRetrySnapshot
                {
                    MissionAttemptId = retry.MissionAttemptId,
                    AttemptNumber = retry.AttemptNumber,
                    IsRetryAvailable = retry.IsRetryAvailable,
                    ReadyParticipantUserIds = retry.ReadyParticipantUserIds,
                    AvailableMissionRetrySubmissionId = retry.AvailableMissionRetrySubmissionId,
                    Status = MatchGameplayContractEnumMapper.MapMissionRetryStatus(retry.Status),
                    MissionRetryScheduleId = retry.MissionRetryScheduleId,
                    RemainingDelayMilliseconds = retry.RemainingDelayMilliseconds,
                    MissingParticipantUserIds = retry.MissingParticipantUserIds
                };
            }

            return mapped;
        }

        private static Contract.MissionTransitionSnapshot MapTransition(AppModels.MissionTransitionSnapshot transition)
        {
            Contract.MissionTransitionSnapshot mapped = null;

            if (transition != null)
            {
                mapped = new Contract.MissionTransitionSnapshot
                {
                    MissionAttemptId = transition.MissionAttemptId,
                    AttemptNumber = transition.AttemptNumber,
                    Status = MatchGameplayContractEnumMapper.MapMissionTransitionStatus(transition.Status),
                    Kind = MatchGameplayContractEnumMapper.MapMissionTransitionKind(transition.Kind),
                    MissionTransitionScheduleId = transition.MissionTransitionScheduleId,
                    RemainingDelayMilliseconds = transition.RemainingDelayMilliseconds,
                    MissingParticipantUserIds = transition.MissingParticipantUserIds,
                    DestinationMissionNumber = transition.DestinationMissionNumber,
                    TargetMissionCount = transition.TargetMissionCount
                };
            }

            return mapped;
        }

        private static Contract.PlayerRadioCommunicationSnapshot MapRadioCommunication(
            AppModels.PlayerRadioCommunicationSnapshot communication)
        {
            return new Contract.PlayerRadioCommunicationSnapshot
            {
                ParticipantUserId = communication.ParticipantUserId,
                CommunicatedCardId = communication.CommunicatedCardId,
                Marker = MatchGameplayContractEnumMapper.MapRadioCommunicationMarker(communication.Marker),
                HasCommunicatedCardBeenPlayed = communication.HasCommunicatedCardBeenPlayed
            };
        }

        private static Contract.MissionConditionProgressSnapshot MapConditionProgress(
            AppModels.MissionConditionProgressSnapshot progress)
        {
            Contract.MissionConditionProgressSnapshot mapped = null;
            if (progress != null)
            {
                mapped = new Contract.MissionConditionProgressSnapshot
                {
                    TricksWonWithNormalOneCount = progress.TricksWonWithNormalOneCount,
                    SpecialWinningCardIds = progress.SpecialWinningCardIds,
                    CapturedHeartCardCount = progress.CapturedHeartCardCount
                };
            }

            return mapped;
        }

        private static Contract.RadioAvailabilitySnapshot MapRadioAvailability(
            AppModels.RadioAvailabilitySnapshot availability)
        {
            Contract.RadioAvailabilitySnapshot mapped = null;
            if (availability != null)
            {
                mapped = new Contract.RadioAvailabilitySnapshot
                {
                    IsAvailable = availability.IsAvailable,
                    FailureReason = MatchGameplayContractEnumMapper.MapRadioCommunicationFailureReason(
                        availability.FailureReason)
                };
            }

            return mapped;
        }

        private static Contract.DistressSignalSnapshot MapDistressSignal(AppModels.DistressSignalSnapshot distress)
        {
            Contract.DistressSignalSnapshot mapped = null;
            if (distress != null)
            {
                mapped = new Contract.DistressSignalSnapshot
                {
                    HasUsedDistressSignal = distress.HasUsedDistressSignal,
                    IsInProgress = distress.IsInProgress,
                    AgreedDirection =
                        MatchGameplayContractEnumMapper.MapDistressPassDirection(distress.AgreedDirection),
                    SubmittedParticipantUserIds = distress.SubmittedParticipantUserIds,
                    InitiatorUserId = distress.InitiatorUserId,
                    InitiatorPlayerName = distress.InitiatorPlayerName,
                    HasBeenRejected = distress.HasBeenRejected,
                    CurrentStep = MatchGameplayContractEnumMapper.MapDistressSignalPhase(distress.CurrentStep),
                    VotedYesUserIds = distress.VotedYesUserIds,
                    LeftDirectionVotesCount = distress.LeftDirectionVotesCount,
                    RightDirectionVotesCount = distress.RightDirectionVotesCount,
                    DirectionVotedUserIds = distress.DirectionVotedUserIds
                };
            }

            return mapped;
        }
    }
}
