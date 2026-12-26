using System;
using System.Collections.Generic;
using System.Linq;
using TrickTakingMissions.Rules.Enums;
using TrickTakingMissions.Rules.Models;

namespace Domain
{
    /// <summary>
    /// Evaluates mission objective captures, simultaneous token conflicts, and ordering precedence rules per trick.
    /// </summary>
    public static class MissionObjectiveEvaluator
    {
        private const int FirstMissionTrickNumber = 1;
        private const int SingleCapturedObjectiveCount = 1;
        private const int SingleArrowObjectiveCount = 1;

        /// <summary>
        /// Evaluates pending objectives captured in the completed trick and updates their completion or failure status.
        /// </summary>
        /// <param name="context">The evaluation context for the completed trick.</param>
        /// <param name="updatedObjectives">The mutable working list of mission objectives for the attempt.</param>
        /// <returns>
        /// A failure <see cref="MissionEvaluationResult"/> when an objective constraint is violated; otherwise, null.
        /// </returns>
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
                    MissionFailureReasonCatalog.ObjectiveCapturedByWrongSeat);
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

        /// <summary>
        /// Validates that multiple ordered, relative arrow, or Omega tokens are not completed in the same trick.
        /// </summary>
        /// <param name="capturedObjectives">The pending objectives captured in the current trick.</param>
        /// <param name="updatedObjectives">The mutable working list of mission objectives.</param>
        /// <returns>
        /// A failure <see cref="MissionEvaluationResult"/> when a simultaneous capture conflict occurs; otherwise,
        /// null.
        /// </returns>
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
                        MissionFailureReasonCatalog.MultipleOrderedTokensInSameTrick);
                }
                if (missionEvaluation == null && arrowObjectives.Length > SingleArrowObjectiveCount)
                {
                    missionEvaluation = FailObjective(updatedObjectives, arrowObjectives[1].CardId,
                        MissionFailureReasonCatalog.MultipleArrowTokensInSameTrick);
                }
                if (missionEvaluation == null && omegaObjective != null)
                {
                    missionEvaluation = FailObjective(updatedObjectives, omegaObjective.CardId,
                        MissionFailureReasonCatalog.OmegaSimultaneousCompletion);
                }
            }

            return missionEvaluation;
        }

        /// <summary>
        /// Validates global numeric ordering, relative arrow precedence, and Omega completion order.
        /// </summary>
        /// <param name="context">The evaluation context for the completed trick.</param>
        /// <param name="capturedObjectives">The pending objectives captured in the current trick.</param>
        /// <param name="updatedObjectives">The mutable working list of mission objectives.</param>
        /// <returns>
        /// A failure <see cref="MissionEvaluationResult"/> when token precedence is violated; otherwise, null.
        /// </returns>
        public static MissionEvaluationResult ValidateOrderPrecedence(MissionEvaluationContext context,
            IReadOnlyList<MissionObjective> capturedObjectives, List<MissionObjective> updatedObjectives)
        {
            int completedObjectiveCount = updatedObjectives.Count(objective =>
                objective.Status == ObjectiveStatus.Completed);
            MissionEvaluationResult missionEvaluation = ValidateReservedNumericPositions(capturedObjectives,
                updatedObjectives, completedObjectiveCount);

            foreach (MissionObjective capturedObjective in capturedObjectives)
            {
                if (missionEvaluation == null)
                {
                    missionEvaluation = ValidateNumericTokenPosition(capturedObjective, completedObjectiveCount,
                        updatedObjectives);
                    if (missionEvaluation == null)
                    {
                        missionEvaluation = ValidateRelativeToken(context, capturedObjective, updatedObjectives);
                    }
                }
            }

            return missionEvaluation;
        }

        /// <summary>
        /// Validates that capturing objectives does not skip past any uncompleted reserved numeric token position.
        /// </summary>
        /// <param name="capturedObjectives">The pending objectives captured in the current trick.</param>
        /// <param name="updatedObjectives">The mutable working list of mission objectives.</param>
        /// <param name="completedObjectiveCount">The number of objectives already completed prior to the trick.</param>
        /// <returns>
        /// A failure <see cref="MissionEvaluationResult"/> when a reserved numeric position is displaced; otherwise,
        /// null.
        /// </returns>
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
                    MissionFailureReasonCatalog.PrecedingOrderTokenNotCompleted);
            }

            return missionEvaluation;
        }

        /// <summary>
        /// Determines whether a pending numeric objective falls within the completion window of the current trick.
        /// </summary>
        /// <param name="objective">The candidate objective to inspect.</param>
        /// <param name="completedObjectiveCount">The number of objectives completed before the trick.</param>
        /// <param name="finalCompletionPosition">The total completed objective count after the trick.</param>
        /// <returns>True if the pending numeric objective would be skipped by the current completion window.</returns>
        public static bool IsDisplacedNumericObjective(MissionObjective objective, int completedObjectiveCount,
            int finalCompletionPosition)
        {
            bool isPendingNumeric = IsNumericObjective(objective) && objective.Status == ObjectiveStatus.Pending;
            bool isWithinCompletionWindow = (int)objective.Token > completedObjectiveCount &&
                (int)objective.Token <= finalCompletionPosition;

            return isPendingNumeric && isWithinCompletionWindow;
        }

        /// <summary>
        /// Validates that a captured objective satisfies exact global completion position constraints.
        /// </summary>
        /// <param name="capturedObjective">The objective captured in the current trick.</param>
        /// <param name="completedObjectiveCount">The number of objectives completed prior to the trick.</param>
        /// <param name="updatedObjectives">The mutable working list of mission objectives.</param>
        /// <returns>
        /// A failure <see cref="MissionEvaluationResult"/> when numeric token position rules fail; otherwise, null.
        /// </returns>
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
                    MissionFailureReasonCatalog.PrecedingOrderTokenNotCompleted);
            }

            return missionEvaluation;
        }

        /// <summary>
        /// Validates relative arrow token ordering and Omega final-objective constraints for a captured objective.
        /// </summary>
        /// <param name="context">The evaluation context for the completed trick.</param>
        /// <param name="capturedObjective">The objective captured in the current trick.</param>
        /// <param name="updatedObjectives">The mutable working list of mission objectives.</param>
        /// <returns>
        /// A failure <see cref="MissionEvaluationResult"/> when relative precedence is violated; otherwise, null.
        /// </returns>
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
                        MissionFailureReasonCatalog.PrecedingArrowTokenNotCompleted);
                }
            }
            else if (capturedObjective.Token == ObjectiveTokenType.Omega)
            {
                missionEvaluation = ValidateOmegaPrecedence(context, capturedObjective, updatedObjectives);
            }

            return missionEvaluation;
        }

        /// <summary>
        /// Determines whether an objective is an uncompleted arrow predecessor of the specified target arrow token.
        /// </summary>
        /// <param name="objective">The objective to inspect.</param>
        /// <param name="targetToken">The captured arrow token being evaluated.</param>
        /// <returns>True if the objective has an earlier arrow token and is not yet completed.</returns>
        public static bool IsPendingArrowPredecessor(MissionObjective objective, ObjectiveTokenType targetToken)
        {
            bool isEarlierArrow = IsArrowObjective(objective) && objective.Token < targetToken;
            return isEarlierArrow && objective.Status != ObjectiveStatus.Completed;
        }

        /// <summary>
        /// Determines whether the objective carries a strict global numeric order token (1 through 5).
        /// </summary>
        /// <param name="objective">The objective to inspect.</param>
        /// <returns>
        /// True if the objective token is between <see cref="ObjectiveTokenType.OrderOne"/> and five.
        /// </returns>
        public static bool IsNumericObjective(MissionObjective objective)
        {
            return objective.Token >= ObjectiveTokenType.OrderOne && objective.Token <= ObjectiveTokenType.OrderFive;
        }

        /// <summary>
        /// Determines whether the objective carries a relative arrow precedence token.
        /// </summary>
        /// <param name="objective">The objective to inspect.</param>
        /// <returns>True if the objective token is one of the relative arrow tokens.</returns>
        public static bool IsArrowObjective(MissionObjective objective)
        {
            return objective.Token >= ObjectiveTokenType.ArrowOne && objective.Token <= ObjectiveTokenType.ArrowFour;
        }

        /// <summary>
        /// Validates that an Omega-token objective is completed last (and in the final trick when required by Mission
        /// 48).
        /// </summary>
        /// <param name="context">The evaluation context for the completed trick.</param>
        /// <param name="capturedObjective">The captured Omega objective.</param>
        /// <param name="updatedObjectives">The mutable working list of mission objectives.</param>
        /// <returns>
        /// A failure <see cref="MissionEvaluationResult"/> when Omega completion constraints fail; otherwise, null.
        /// </returns>
        public static MissionEvaluationResult ValidateOmegaPrecedence(MissionEvaluationContext context,
            MissionObjective capturedObjective, List<MissionObjective> updatedObjectives)
        {
            MissionEvaluationResult missionEvaluation = null;
            bool hasOtherPendingObjective = updatedObjectives.Any(objective =>
                objective.CardId != capturedObjective.CardId && objective.Status != ObjectiveStatus.Completed);

            if (hasOtherPendingObjective)
            {
                missionEvaluation = FailObjective(updatedObjectives, capturedObjective.CardId,
                    MissionFailureReasonCatalog.OmegaObjectiveNotCompletedLast);
            }
            else if (context.Definition.SpecialRule == SpecialMissionRuleType.M48_OmegaObjectiveCompletedInLastTrick &&
                context.CurrentTrickNumber != context.TotalTricksInMission)
            {
                missionEvaluation = FailObjective(updatedObjectives, capturedObjective.CardId,
                    MissionFailureReasonCatalog.Mission48OmegaNotInLastTrick);
            }

            return missionEvaluation;
        }

        /// <summary>
        /// Marks the specified objective card as failed and produces a failed <see cref="MissionEvaluationResult"/>.
        /// </summary>
        /// <param name="updatedObjectives">The mutable working list of mission objectives.</param>
        /// <param name="failedCardId">The card identifier of the objective that failed.</param>
        /// <param name="failureReason">The standardized domain failure reason message.</param>
        /// <returns>A failed <see cref="MissionEvaluationResult"/> containing the updated objective states.</returns>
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

        /// <summary>
        /// Marks all captured objectives as completed at the specified trick number.
        /// </summary>
        /// <param name="completedTrickNumber">The one-based trick number in which the objectives were won.</param>
        /// <param name="capturedObjectives">The objectives captured in the completed trick.</param>
        /// <param name="updatedObjectives">The mutable working list of mission objectives to update in place.</param>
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
