using System;
using System.Collections.Generic;
using System.Linq;
using Application.Models;
using Application.Ports;
using Domain;
using TrickTakingMissions.Rules.Enums;
using TrickTakingMissions.Rules.Models;
using TrickTakingMissions.Rules.Rules;

namespace Application.UseCases
{
    /// <summary>
    /// Prepares initial, repeated and sequential mission attempts through the same private dealing path.
    /// </summary>
    internal static class MissionAttemptPreparation
    {
        internal const int InitialMissionAttemptId = 1;

        internal static PreparedMissionAttempt Prepare(MissionAttemptPreparationContext preparationContext,
            IMissionDeckDealer missionDeckDealer)
        {
            MissionDefinition missionDefinition = MissionCatalog.GetMission(preparationContext.MissionNumber);
            MissionDeal missionDeal = missionDeckDealer.CreateMissionDeal(preparationContext.ParticipantUserIds.Length);
            IReadOnlyList<MissionObjective> objectives = missionDeckDealer.CreateMissionObjectives(missionDefinition);
            return CreatePreparedAttempt(preparationContext, missionDeal, objectives);
        }

        internal static bool CanPrepareMission(int missionNumber)
        {
            return MissionImplementationPolicy.CanPrepare(missionNumber);
        }

        private static PreparedMissionAttempt CreatePreparedAttempt(MissionAttemptPreparationContext preparationContext,
            MissionDeal missionDeal, IReadOnlyList<MissionObjective> objectives)
        {
            return new PreparedMissionAttempt
            {
                MissionAttempt = new MissionAttemptState
                {
                    MissionAttemptId = preparationContext.MissionAttemptId,
                    MissionNumber = preparationContext.MissionNumber,
                    AttemptNumber = preparationContext.AttemptNumber,
                    CaptainSeat = missionDeal.CaptainSeat,
                    CurrentObjectiveDraftSeat = missionDeal.CaptainSeat,
                    PlayerCount = preparationContext.ParticipantUserIds.Length,
                    Phase = MissionSpecialPreparationPolicy.GetInitialPhase(
                        MissionCatalog.GetMission(preparationContext.MissionNumber)),
                    RoleConfig = CreateInitialMissionRoles(preparationContext.MissionNumber, missionDeal),
                    Status = MissionAttemptStatus.InProgress,
                    Objectives = objectives.ToArray(),
                    HasUsedDistressSignal = false,
                    RadioCommunicationsBySeat = Enumerable.Range(0, preparationContext.ParticipantUserIds.Length)
                        .Select(seatIndex => new PlayerRadioCommunicationState
                        {
                            Seat = (byte)seatIndex,
                            HasUsedCommunicationToken = false,
                            IsSilencedByCaptain = false,
                            CommunicatedCard = null,
                            TokenPosition = RadioTokenPosition.Highest
                        }).ToArray()
                },
                PlayerHandCardIdsBySeat = missionDeal.HandsBySeat.Select(hand =>
                    hand.Select(card => card.IdCard).ToList()).ToArray(),
                WonCardIdsBySeat = preparationContext.ParticipantUserIds.Select(_ => new List<int>()).ToArray(),
                WonTrickCountsBySeat = new int[preparationContext.ParticipantUserIds.Length],
                MaximumMissionTrickCount = missionDeal.TotalTricksInMission,
                ObjectiveCardIdsByObjectiveId = objectives.ToDictionary(_ => Guid.NewGuid(),
                    objective => objective.CardId),
                ObjectiveDraftSubmissionId = Guid.NewGuid()
            };
        }

        private static MissionRoleConfiguration CreateInitialMissionRoles(int missionNumber, MissionDeal missionDeal)
        {
            MissionRoleConfiguration roles = MissionRoleConfiguration.Default;
            if (MissionCatalog.GetMission(missionNumber).SpecialRule ==
                SpecialMissionRuleType.M46_SeatLeftOfHeartNineWinsAllHearts)
            {
                roles = roles with
                {
                    HeartNineOwnerSeat = MissionObjectiveDealRuleSet.GetHeartNineOwnerSeat(missionDeal.HandsBySeat)
                };
            }
            return roles;
        }
    }
}
