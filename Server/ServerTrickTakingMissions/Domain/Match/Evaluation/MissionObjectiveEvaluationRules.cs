using System;
using System.Collections.Generic;
using System.Linq;
using TrickTakingMissions.Rules.Enums;
using TrickTakingMissions.Rules.Models;

namespace Domain
{
    public static class MissionObjectiveEvaluationRules
    {
        private const int FirstMissionTrickNumber = 1;
        private const int SingleCapturedObjectiveCount = 1;
        private const int SingleArrowObjectiveCount = 1;

        public static MissionEvaluationResult EvaluateObjectivesInTrick(MissionEvaluationContext context,
            List<MissionObjective> updatedObjectives)
        {
            MissionObjective[] capturedObjectives = updatedObjectives.Where(objective =>
                objective.Status == ObjectiveStatus.Pending && context.CompletedTrickPlays.Any(play =>
                    play.Card.IdCard == objective.CardId)).ToArray();
            MissionObjective wrongCapture = capturedObjectives.FirstOrDefault(objective =>
                objective.AssignedSeat != context.WinningPlay.Seat);
            MissionEvaluationResult missionEvaluation = null;

            if (wrongCapture != null)
            {
                missionEvaluation = FailObjective(updatedObjectives, wrongCapture.CardId,
                    MissionFailureReasons.ObjectiveCapturedByWrongSeat);
            }
            if (missionEvaluation == null)
            {
                missionEvaluation = ValidateSimultaneousCaptureConflicts(capturedObjectives, updatedObjectives);
            }
            if (missionEvaluation == null)
            {
                missionEvaluation = ValidateOrderPrecedence(context, capturedObjectives, updatedObjectives);
            }
            if (missionEvaluation == null)
            {
                ApplyCompletedObjectives(context.CurrentTrickNumber, capturedObjectives, updatedObjectives);
            }

            return missionEvaluation;
        }

        public static MissionEvaluationResult ValidateSimultaneousCaptureConflicts(
            IReadOnlyList<MissionObjective> capturedObjectives, List<MissionObjective> updatedObjectives)
        {
            MissionEvaluationResult missionEvaluation = null;
            if (capturedObjectives.Count > SingleCapturedObjectiveCount)
            {
                MissionObjective numericObjective = capturedObjectives.FirstOrDefault(IsNumericObjective);
                MissionObjective[] arrowObjectives = capturedObjectives.Where(IsArrowObjective).ToArray();
                MissionObjective omegaObjective = capturedObjectives.FirstOrDefault(objective =>
                    objective.Token == ObjectiveTokenType.Omega);
                if (numericObjective != null)
                {
                    missionEvaluation = FailObjective(updatedObjectives, numericObjective.CardId,
                        MissionFailureReasons.MultipleOrderedTokensInSameTrick);
                }
                if (missionEvaluation == null && arrowObjectives.Length > SingleArrowObjectiveCount)
                {
                    missionEvaluation = FailObjective(updatedObjectives, arrowObjectives[1].CardId,
                        MissionFailureReasons.MultipleArrowTokensInSameTrick);
                }
                if (missionEvaluation == null && omegaObjective != null)
                {
                    missionEvaluation = FailObjective(updatedObjectives, omegaObjective.CardId,
                        MissionFailureReasons.OmegaSimultaneousCompletion);
                }
            }

            return missionEvaluation;
        }

        public static MissionEvaluationResult ValidateOrderPrecedence(MissionEvaluationContext context,
            IReadOnlyList<MissionObjective> capturedObjectives, List<MissionObjective> updatedObjectives)
        {
            int completedObjectiveCount = updatedObjectives.Count(objective =>
                objective.Status == ObjectiveStatus.Completed);
            MissionEvaluationResult missionEvaluation = ValidateReservedNumericPositions(
                capturedObjectives, updatedObjectives, completedObjectiveCount);

            foreach (MissionObjective capturedObjective in capturedObjectives)
            {
                if (missionEvaluation == null)
                {
                    missionEvaluation = ValidateNumericTokenPosition(
                        capturedObjective, completedObjectiveCount, updatedObjectives);
                    if (missionEvaluation == null)
                    {
                        missionEvaluation = ValidateRelativeToken(context, capturedObjective, updatedObjectives);
                    }
                }
            }

            return missionEvaluation;
        }

        public static MissionEvaluationResult ValidateReservedNumericPositions(
            IReadOnlyList<MissionObjective> capturedObjectives, List<MissionObjective> updatedObjectives,
            int completedObjectiveCount)
        {
            int finalCompletionPosition = completedObjectiveCount + capturedObjectives.Count;
            MissionObjective displacedObjective = updatedObjectives.FirstOrDefault(objective =>
                IsDisplacedNumericObjective(objective, completedObjectiveCount, finalCompletionPosition) &&
                !capturedObjectives.Contains(objective));
            MissionEvaluationResult missionEvaluation = null;

            if (displacedObjective != null)
            {
                missionEvaluation = FailObjective(updatedObjectives, displacedObjective.CardId,
                    MissionFailureReasons.PrecedingOrderTokenNotCompleted);
            }

            return missionEvaluation;
        }

        public static bool IsDisplacedNumericObjective(MissionObjective objective, int completedObjectiveCount,
            int finalCompletionPosition)
        {
            bool isPendingNumeric = IsNumericObjective(objective) && objective.Status == ObjectiveStatus.Pending;
            bool isWithinCompletionWindow = (int)objective.Token > completedObjectiveCount &&
                (int)objective.Token <= finalCompletionPosition;

            return isPendingNumeric && isWithinCompletionWindow;
        }

        public static MissionEvaluationResult ValidateNumericTokenPosition(MissionObjective capturedObjective,
            int completedObjectiveCount, List<MissionObjective> updatedObjectives)
        {
            int completionPosition = completedObjectiveCount + 1;
            bool isNumericPositionInvalid = IsNumericObjective(capturedObjective) &&
                (int)capturedObjective.Token != completionPosition;
            MissionObjective reservedObjective = updatedObjectives.FirstOrDefault(objective =>
                IsNumericObjective(objective) && (int)objective.Token == completionPosition &&
                objective.Status != ObjectiveStatus.Completed);
            bool isReservedPositionTaken = !IsNumericObjective(capturedObjective) && reservedObjective != null;
            MissionEvaluationResult missionEvaluation = null;

            if (isNumericPositionInvalid || isReservedPositionTaken)
            {
                int failedCardId = isReservedPositionTaken ? reservedObjective.CardId : capturedObjective.CardId;
                missionEvaluation = FailObjective(updatedObjectives, failedCardId,
                    MissionFailureReasons.PrecedingOrderTokenNotCompleted);
            }

            return missionEvaluation;
        }

        public static MissionEvaluationResult ValidateRelativeToken(MissionEvaluationContext context,
            MissionObjective capturedObjective, List<MissionObjective> updatedObjectives)
        {
            MissionEvaluationResult missionEvaluation = null;

            if (IsArrowObjective(capturedObjective))
            {
                bool hasPendingPredecessor = updatedObjectives.Any(objective =>
                    IsPendingArrowPredecessor(objective, capturedObjective.Token));
                if (hasPendingPredecessor)
                {
                    missionEvaluation = FailObjective(updatedObjectives, capturedObjective.CardId,
                        MissionFailureReasons.PrecedingArrowTokenNotCompleted);
                }
            }
            else if (capturedObjective.Token == ObjectiveTokenType.Omega)
            {
                missionEvaluation = ValidateOmegaPrecedence(context, capturedObjective, updatedObjectives);
            }

            return missionEvaluation;
        }

        public static bool IsPendingArrowPredecessor(MissionObjective objective, ObjectiveTokenType targetToken)
        {
            bool isEarlierArrow = IsArrowObjective(objective) && objective.Token < targetToken;
            return isEarlierArrow && objective.Status != ObjectiveStatus.Completed;
        }

        public static bool IsNumericObjective(MissionObjective objective)
        {
            return objective.Token >= ObjectiveTokenType.OrderOne && objective.Token <= ObjectiveTokenType.OrderFive;
        }

        public static bool IsArrowObjective(MissionObjective objective)
        {
            return objective.Token >= ObjectiveTokenType.ArrowOne && objective.Token <= ObjectiveTokenType.ArrowFour;
        }

        public static MissionEvaluationResult ValidateOmegaPrecedence(MissionEvaluationContext context,
            MissionObjective capturedObjective, List<MissionObjective> updatedObjectives)
        {
            MissionEvaluationResult missionEvaluation = null;
            bool hasOtherPendingObjective = updatedObjectives.Any(objective =>
                objective.CardId != capturedObjective.CardId && objective.Status != ObjectiveStatus.Completed);

            if (hasOtherPendingObjective)
            {
                missionEvaluation = FailObjective(updatedObjectives, capturedObjective.CardId,
                    MissionFailureReasons.OmegaObjectiveNotCompletedLast);
            }
            else if (context.Definition.SpecialRule == SpecialMissionRuleType.M48_OmegaObjectiveCompletedInLastTrick &&
                context.CurrentTrickNumber != context.TotalTricksInMission)
            {
                missionEvaluation = FailObjective(updatedObjectives, capturedObjective.CardId,
                    MissionFailureReasons.Mission48OmegaNotInLastTrick);
            }

            return missionEvaluation;
        }

        public static MissionEvaluationResult FailObjective(List<MissionObjective> updatedObjectives,
            int failedCardId, string failureReason)
        {
            int objectiveIndex = updatedObjectives.FindIndex(objective => objective.CardId == failedCardId);

            if (objectiveIndex >= 0)
            {
                updatedObjectives[objectiveIndex] = updatedObjectives[objectiveIndex] with
                {
                    Status = ObjectiveStatus.Failed
                };
            }

            return MissionEvaluationResult.Fail(updatedObjectives, failureReason);
        }

        public static void ApplyCompletedObjectives(int completedTrickNumber,
            IReadOnlyList<MissionObjective> capturedObjectives, List<MissionObjective> updatedObjectives)
        {
            foreach (MissionObjective capturedObjective in capturedObjectives)
            {
                int objectiveIndex = updatedObjectives.FindIndex(objective =>
                    objective.CardId == capturedObjective.CardId);

                updatedObjectives[objectiveIndex] = capturedObjective with
                {
                    Status = ObjectiveStatus.Completed,
                    CompletedAtTrickNumber = completedTrickNumber
                };
            }
        }
    }
}
