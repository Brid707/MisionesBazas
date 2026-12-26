using System.Collections.Generic;
using System.Linq;
using TrickTakingMissions.Rules.Enums;
using TrickTakingMissions.Rules.Models;

namespace Domain
{
    /// <summary>
    /// Outcome of evaluating a completed trick against mission objectives and special rules.
    /// </summary>
    public sealed record MissionEvaluationResult
    {
        private static readonly IReadOnlyDictionary<string, MissionEvaluationFailureCode> FailureCodes =
            new Dictionary<string, MissionEvaluationFailureCode>
            {
                { MissionFailureReasonCatalog.ObjectiveCapturedByWrongSeat,
                    MissionEvaluationFailureCode.ObjectiveCapturedByWrongSeat },
                { MissionFailureReasonCatalog.MultipleOrderedTokensInSameTrick,
                    MissionEvaluationFailureCode.MultipleOrderedTokensInSameTrick },
                { MissionFailureReasonCatalog.MultipleArrowTokensInSameTrick,
                    MissionEvaluationFailureCode.MultipleArrowTokensInSameTrick },
                { MissionFailureReasonCatalog.OmegaSimultaneousCompletion,
                    MissionEvaluationFailureCode.OmegaSimultaneousCompletion },
                { MissionFailureReasonCatalog.PrecedingOrderTokenNotCompleted,
                    MissionEvaluationFailureCode.PrecedingOrderTokenNotCompleted },
                { MissionFailureReasonCatalog.PrecedingArrowTokenNotCompleted,
                    MissionEvaluationFailureCode.PrecedingArrowTokenNotCompleted },
                { MissionFailureReasonCatalog.OmegaObjectiveNotCompletedLast,
                    MissionEvaluationFailureCode.OmegaObjectiveNotCompletedLast },
                { MissionFailureReasonCatalog.ObjectivesIncompleteAtMissionEnd,
                    MissionEvaluationFailureCode.ObjectivesIncompleteAtMissionEnd },
                { MissionFailureReasonCatalog.Mission48OmegaNotInLastTrick,
                    MissionEvaluationFailureCode.Mission48OmegaNotInLastTrick },
                { MissionFailureReasonCatalog.Mission09NoTrickWonWithOne,
                    MissionEvaluationFailureCode.NormalOneDidNotWinTrick },
                { MissionFailureReasonCatalog.Mission13SpecialCardLostTrick,
                    MissionEvaluationFailureCode.SpecialCardLostTrick },
                { MissionFailureReasonCatalog.Mission13NotAllSpecialCardsWon,
                    MissionEvaluationFailureCode.SpecialCardsDidNotWinAllRequiredTricks },
                { MissionFailureReasonCatalog.Mission16TrickWonWithNine,
                    MissionEvaluationFailureCode.NormalNineWonTrick },
                { MissionFailureReasonCatalog.Mission05AllPlayersWonTrick,
                    MissionEvaluationFailureCode.AllParticipantsWonAtLeastOneTrick },
                { MissionFailureReasonCatalog.Mission26LessTwoTricksWonWithOne,
                    MissionEvaluationFailureCode.InsufficientNormalOneWinningTricks },
                { MissionFailureReasonCatalog.Mission29TrickDifferenceExceeded,
                    MissionEvaluationFailureCode.WonTrickDifferenceExceeded },
                { MissionFailureReasonCatalog.Mission33RoleUnassigned,
                    MissionEvaluationFailureCode.SingleTrickWinnerUnassigned },
                { MissionFailureReasonCatalog.Mission33WonWithSpecialCard,
                    MissionEvaluationFailureCode.SelectedParticipantWonWithSpecialCard },
                { MissionFailureReasonCatalog.Mission33WonMultipleTricks,
                    MissionEvaluationFailureCode.SelectedParticipantWonMultipleTricks },
                { MissionFailureReasonCatalog.Mission33DidNotWinExactlyOneTrick,
                    MissionEvaluationFailureCode.SelectedParticipantDidNotWinExactlyOneTrick },
                { MissionFailureReasonCatalog.Mission34CaptainDidNotWinFirstTrick,
                    MissionEvaluationFailureCode.CaptainDidNotWinFirstTrick },
                { MissionFailureReasonCatalog.Mission34CaptainDidNotWinLastTrick,
                    MissionEvaluationFailureCode.CaptainDidNotWinLastTrick },
                { MissionFailureReasonCatalog.Mission41RoleUnassigned,
                    MissionEvaluationFailureCode.FirstAndLastWinnerUnassigned },
                { MissionFailureReasonCatalog.Mission41FirstTrickNotWonBySelected,
                    MissionEvaluationFailureCode.FirstTrickWonByWrongParticipant },
                { MissionFailureReasonCatalog.Mission41FirstTrickWonWithSpecial,
                    MissionEvaluationFailureCode.FirstTrickWonWithSpecialCard },
                { MissionFailureReasonCatalog.Mission41IntermediateTrickWonBySelected,
                    MissionEvaluationFailureCode.IntermediateTrickWonBySelectedParticipant },
                { MissionFailureReasonCatalog.Mission41LastTrickNotWonBySelected,
                    MissionEvaluationFailureCode.LastTrickWonByWrongParticipant },
                { MissionFailureReasonCatalog.Mission41LastTrickWonWithSpecial,
                    MissionEvaluationFailureCode.LastTrickWonWithSpecialCard },
                { MissionFailureReasonCatalog.Mission44SpecialOrderViolated,
                    MissionEvaluationFailureCode.SpecialCardWinningOrderViolated },
                { MissionFailureReasonCatalog.Mission46HeartNineUnidentified,
                    MissionEvaluationFailureCode.HeartNineOwnerUnidentified },
                { MissionFailureReasonCatalog.Mission46HeartCapturedByWrongSeat,
                    MissionEvaluationFailureCode.HeartCapturedByWrongParticipant },
                { MissionFailureReasonCatalog.Mission46HeartsIncomplete,
                    MissionEvaluationFailureCode.HeartCardsNotAllCaptured },
                { MissionFailureReasonCatalog.Mission50RolesUnassigned,
                    MissionEvaluationFailureCode.TrickDistributionUnassigned },
                { MissionFailureReasonCatalog.Mission50FirstFourTricksWrongWinner,
                    MissionEvaluationFailureCode.InitialTricksWonByWrongParticipant },
                { MissionFailureReasonCatalog.Mission50FirstFourWinnerWonExtra,
                    MissionEvaluationFailureCode.InitialTrickWinnerWonExtra },
                { MissionFailureReasonCatalog.Mission50LastTrickWinnerWonEarly,
                    MissionEvaluationFailureCode.FinalTrickWinnerWonEarly },
                { MissionFailureReasonCatalog.Mission50LastTrickWrongWinner,
                    MissionEvaluationFailureCode.FinalTrickWonByWrongParticipant },
                { MissionFailureReasonCatalog.Mission50RemainingPlayerWonNoTrick,
                    MissionEvaluationFailureCode.RemainingParticipantWonNoTrick },
                { MissionFailureReasonCatalog.Mission48PendingNonOmegaBeforeLastTrick,
                    MissionEvaluationFailureCode.Mission48PendingNonOmegaBeforeLastTrick }
            };

        public MissionAttemptStatus OverallStatus { get; init; }

        public IReadOnlyList<MissionObjective> UpdatedObjectives { get; init; }

        public string Message { get; init; }

        public MissionEvaluationFailureCode FailureCode { get; init; }

        public static MissionEvaluationResult CreateSuccess(IReadOnlyList<MissionObjective> objectives,
            string message = null)
        {
            return new MissionEvaluationResult
            {
                OverallStatus = MissionAttemptStatus.Succeeded,
                UpdatedObjectives = objectives.ToArray(),
                Message = message
            };
        }

        public static MissionEvaluationResult CreateInProgress(IReadOnlyList<MissionObjective> objectives,
            string message = null)
        {
            return new MissionEvaluationResult
            {
                OverallStatus = MissionAttemptStatus.InProgress,
                UpdatedObjectives = objectives.ToArray(),
                Message = message
            };
        }

        public static MissionEvaluationResult Fail(IReadOnlyList<MissionObjective> objectives, string reason)
        {
            return new MissionEvaluationResult
            {
                OverallStatus = MissionAttemptStatus.Failed,
                UpdatedObjectives = objectives.ToArray(),
                FailureCode = GetFailureCode(reason),
                Message = reason
            };
        }

        private static MissionEvaluationFailureCode GetFailureCode(string failureReason)
        {
            MissionEvaluationFailureCode failureCode = MissionEvaluationFailureCode.SpecialMissionConstraint;
            if (failureReason != null &&
                FailureCodes.TryGetValue(failureReason, out MissionEvaluationFailureCode knownFailureCode))
            {
                failureCode = knownFailureCode;
            }
            return failureCode;
        }
    }
}
