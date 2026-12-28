using System;
using System.Collections.Generic;
using System.Linq;
using Application.Models;
using Domain;
using TrickTakingMissions.Rules.Enums;
using TrickTakingMissions.Rules.Models;

namespace Application.UseCases
{
    internal static class MatchObjectiveDraftSnapshotProjector
    {
        private static readonly IReadOnlyDictionary<ObjectiveTokenType, MissionObjectiveToken> ObjectiveTokens =
            new Dictionary<ObjectiveTokenType, MissionObjectiveToken>
            {
                { ObjectiveTokenType.None, MissionObjectiveToken.None },
                { ObjectiveTokenType.OrderOne, MissionObjectiveToken.OrderOne },
                { ObjectiveTokenType.OrderTwo, MissionObjectiveToken.OrderTwo },
                { ObjectiveTokenType.OrderThree, MissionObjectiveToken.OrderThree },
                { ObjectiveTokenType.OrderFour, MissionObjectiveToken.OrderFour },
                { ObjectiveTokenType.OrderFive, MissionObjectiveToken.OrderFive },
                { ObjectiveTokenType.ArrowOne, MissionObjectiveToken.ArrowOne },
                { ObjectiveTokenType.ArrowTwo, MissionObjectiveToken.ArrowTwo },
                { ObjectiveTokenType.ArrowThree, MissionObjectiveToken.ArrowThree },
                { ObjectiveTokenType.ArrowFour, MissionObjectiveToken.ArrowFour },
                { ObjectiveTokenType.Omega, MissionObjectiveToken.Omega }
            };

        internal static PlayerMissionPreparationSnapshot CreateMissionPreparation(MatchState matchState,
            int participantSeat)
        {
            MissionAttemptState attempt = matchState.MissionAttempt;
            MissionPreparationStage stage = MatchSpecialPreparationSnapshotProjector.GetPreparationStage(matchState);
            var snapshot = new PlayerMissionPreparationSnapshot
            {
                AvailableObjectiveDraftSubmissionId = GetAvailableDraftSubmissionId(matchState, participantSeat),
                MissionAttemptId = attempt.MissionAttemptId,
                MissionNumber = attempt.MissionNumber,
                Stage = stage,
                MissionPreparationStageId = matchState.MissionPreparationStageId,
                EligibleRoleParticipantUserIds =
                    MatchSpecialPreparationSnapshotProjector.GetEligibleRoleParticipants(matchState, participantSeat),
                CanRespondToBlindObjectives = stage == MissionPreparationStage.BlindResponses &&
                    HasPendingBlindResponse(matchState, participantSeat),
                BlindObjectiveResponses = CreateBlindObjectiveResponses(matchState),
                SilencedParticipantUserId = MatchSpecialPreparationSnapshotProjector.GetParticipantForRole(matchState,
                    attempt.RoleConfig?.SilencedPlayerSeat),
                SoleObjectiveAssigneeUserId = MatchSpecialPreparationSnapshotProjector.GetParticipantForRole(matchState,
                    attempt.RoleConfig?.SoleObjectiveAssigneeSeat),
                SingleTrickWinnerParticipantUserId = MatchSpecialPreparationSnapshotProjector.GetParticipantForRole(
                    matchState, attempt.RoleConfig?.SingleTrickWinnerSeat),
                IsPreparationComplete = attempt.Phase == MissionAttemptPhase.PlayingTricks ||
                    attempt.Phase == MissionAttemptPhase.Finished,
                CurrentObjectiveDraftPlayerUserId = matchState.ParticipantUserIds[attempt.CurrentObjectiveDraftSeat],
                Objectives = attempt.Objectives.Select(objective => CreateObjectiveSnapshot(matchState, objective))
                    .ToArray()
            };
            ApplyFinalPreparationSnapshot(snapshot, matchState, participantSeat);
            return snapshot;
        }

        private static Guid? GetAvailableDraftSubmissionId(MatchState matchState, int participantSeat)
        {
            MissionAttemptState attempt = matchState.MissionAttempt;
            bool canDraft = participantSeat == attempt.CurrentObjectiveDraftSeat &&
                attempt.Phase == MissionAttemptPhase.ObjectiveDrafting;
            return canDraft ? (Guid?)matchState.CurrentObjectiveDraftSubmissionId : null;
        }

        private static bool HasPendingBlindResponse(MatchState matchState, int participantSeat)
        {
            return participantSeat != matchState.MissionCaptainSeat &&
                !matchState.BlindResponsesBySeat.ContainsKey((byte)participantSeat);
        }

        private static BlindObjectiveParticipantSnapshot[] CreateBlindObjectiveResponses(MatchState matchState)
        {
            return matchState.BlindResponsesBySeat.Select(entry => new BlindObjectiveParticipantSnapshot
            {
                ParticipantUserId = matchState.ParticipantUserIds[entry.Key],
                Response = MatchSpecialPreparationSnapshotProjector.MapBlindResponse(entry.Value)
            }).ToArray();
        }

        private static void ApplyFinalPreparationSnapshot(PlayerMissionPreparationSnapshot snapshot,
            MatchState matchState, int participantSeat)
        {
            MissionAttemptState attempt = matchState.MissionAttempt;
            snapshot.FirstAndLastTrickWinnerParticipantUserId =
                MatchSpecialPreparationSnapshotProjector.GetParticipantForRole(matchState,
                    attempt.RoleConfig?.FirstAndLastTrickWinnerSeat);
            snapshot.FirstFourTricksWinnerParticipantUserId =
                MatchSpecialPreparationSnapshotProjector.GetParticipantForRole(matchState,
                    attempt.RoleConfig?.FirstFourTricksWinnerSeat);
            snapshot.LastTrickWinnerParticipantUserId =
                MatchSpecialPreparationSnapshotProjector.GetParticipantForRole(matchState,
                    attempt.RoleConfig?.LastTrickWinnerSeat);
            snapshot.HeartNineOwnerParticipantUserId = attempt.RoleConfig?.HasIdentifiedHeartNineOwner == true
                ? MatchSpecialPreparationSnapshotProjector.GetParticipantForRole(matchState,
                    attempt.RoleConfig.HeartNineOwnerSeat)
                : null;
            snapshot.RequiredHeartCaptureParticipantUserId =
                attempt.RoleConfig?.HasIdentifiedHeartNineOwner == true
                ? MatchSpecialPreparationSnapshotProjector.GetParticipantForRole(matchState,
                    MissionSpecialPreparationPolicy.GetRequiredHeartCaptureSeat(attempt.RoleConfig,
                        attempt.PlayerCount))
                : null;
            snapshot.CanIdentifyHeartNineOwnership =
                MatchSpecialPreparationSnapshotProjector.GetPreparationStage(matchState) ==
                MissionPreparationStage.HeartNineIdentification && attempt.RoleConfig?.HeartNineOwnerSeat ==
                    participantSeat;
        }

        internal static MissionObjectiveSnapshot CreateObjectiveSnapshot(MatchState matchState,
            MissionObjective objective)
        {
            return new MissionObjectiveSnapshot
            {
                MissionObjectiveId = matchState.ObjectiveCardIdsByObjectiveId
                    .Single(entry => entry.Value == objective.CardId).Key,
                CardId = objective.IsRevealed ? (int?)objective.CardId : null,
                Token = ObjectiveTokens[objective.Token],
                AssignedPlayerUserId = objective.AssignedSeat.HasValue
                    ? (int?)matchState.ParticipantUserIds[objective.AssignedSeat.Value] : null,
                Status = MissionEvaluationMapper.MapObjectiveStatus(objective.Status),
                CompletedAtTrickNumber = objective.CompletedAtTrickNumber,
                IsRevealed = objective.IsRevealed
            };
        }
    }
}
