using System;
using System.Collections.Generic;
using Application.Models;
using Domain;
using TrickTakingMissions.Rules.Enums;

namespace Application.UseCases
{
    /// <summary>Maps domain evaluation values to application snapshots without referencing WCF.</summary>
    internal static class MissionEvaluationMapper
    {
        private static readonly IReadOnlyDictionary<MissionEvaluationFailureCode, MissionEvaluationFailureReason>
            FailureReasons = new Dictionary<MissionEvaluationFailureCode, MissionEvaluationFailureReason>
            {
                [MissionEvaluationFailureCode.None] = MissionEvaluationFailureReason.None,
                [MissionEvaluationFailureCode.ObjectiveCapturedByWrongSeat] =
                    MissionEvaluationFailureReason.ObjectiveCapturedByWrongSeat,
                [MissionEvaluationFailureCode.MultipleOrderedTokensInSameTrick] =
                    MissionEvaluationFailureReason.MultipleOrderedTokensInSameTrick,
                [MissionEvaluationFailureCode.MultipleArrowTokensInSameTrick] =
                    MissionEvaluationFailureReason.MultipleArrowTokensInSameTrick,
                [MissionEvaluationFailureCode.OmegaSimultaneousCompletion] =
                    MissionEvaluationFailureReason.OmegaSimultaneousCompletion,
                [MissionEvaluationFailureCode.PrecedingOrderTokenNotCompleted] =
                    MissionEvaluationFailureReason.PrecedingOrderTokenNotCompleted,
                [MissionEvaluationFailureCode.PrecedingArrowTokenNotCompleted] =
                    MissionEvaluationFailureReason.PrecedingArrowTokenNotCompleted,
                [MissionEvaluationFailureCode.OmegaObjectiveNotCompletedLast] =
                    MissionEvaluationFailureReason.OmegaObjectiveNotCompletedLast,
                [MissionEvaluationFailureCode.ObjectivesIncompleteAtMissionEnd] =
                    MissionEvaluationFailureReason.ObjectivesIncompleteAtMissionEnd,
                [MissionEvaluationFailureCode.Mission48OmegaNotInLastTrick] =
                    MissionEvaluationFailureReason.Mission48OmegaNotInLastTrick,
                [MissionEvaluationFailureCode.Mission48PendingNonOmegaBeforeLastTrick] =
                    MissionEvaluationFailureReason.Mission48PendingNonOmegaBeforeLastTrick,
                [MissionEvaluationFailureCode.NormalOneDidNotWinTrick] =
                    MissionEvaluationFailureReason.NormalOneDidNotWinTrick,
                [MissionEvaluationFailureCode.SpecialCardLostTrick] =
                    MissionEvaluationFailureReason.SpecialCardLostTrick,
                [MissionEvaluationFailureCode.SpecialCardsDidNotWinAllRequiredTricks] =
                    MissionEvaluationFailureReason.SpecialCardsDidNotWinAllRequiredTricks,
                [MissionEvaluationFailureCode.NormalNineWonTrick] = MissionEvaluationFailureReason.NormalNineWonTrick,
                [MissionEvaluationFailureCode.AllParticipantsWonAtLeastOneTrick] =
                    MissionEvaluationFailureReason.AllParticipantsWonAtLeastOneTrick,
                [MissionEvaluationFailureCode.InsufficientNormalOneWinningTricks] =
                    MissionEvaluationFailureReason.InsufficientNormalOneWinningTricks,
                [MissionEvaluationFailureCode.WonTrickDifferenceExceeded] =
                    MissionEvaluationFailureReason.WonTrickDifferenceExceeded,
                [MissionEvaluationFailureCode.SingleTrickWinnerUnassigned] =
                    MissionEvaluationFailureReason.SingleTrickWinnerUnassigned,
                [MissionEvaluationFailureCode.SelectedParticipantWonWithSpecialCard] =
                    MissionEvaluationFailureReason.SelectedParticipantWonWithSpecialCard,
                [MissionEvaluationFailureCode.SelectedParticipantWonMultipleTricks] =
                    MissionEvaluationFailureReason.SelectedParticipantWonMultipleTricks,
                [MissionEvaluationFailureCode.SelectedParticipantDidNotWinExactlyOneTrick] =
                    MissionEvaluationFailureReason.SelectedParticipantDidNotWinExactlyOneTrick,
                [MissionEvaluationFailureCode.CaptainDidNotWinFirstTrick] =
                    MissionEvaluationFailureReason.CaptainDidNotWinFirstTrick,
                [MissionEvaluationFailureCode.CaptainDidNotWinLastTrick] =
                    MissionEvaluationFailureReason.CaptainDidNotWinLastTrick,
                [MissionEvaluationFailureCode.FirstAndLastWinnerUnassigned] =
                    MissionEvaluationFailureReason.FirstAndLastWinnerUnassigned,
                [MissionEvaluationFailureCode.FirstTrickWonByWrongParticipant] =
                    MissionEvaluationFailureReason.FirstTrickWonByWrongParticipant,
                [MissionEvaluationFailureCode.FirstTrickWonWithSpecialCard] =
                    MissionEvaluationFailureReason.FirstTrickWonWithSpecialCard,
                [MissionEvaluationFailureCode.IntermediateTrickWonBySelectedParticipant] =
                    MissionEvaluationFailureReason.IntermediateTrickWonBySelectedParticipant,
                [MissionEvaluationFailureCode.LastTrickWonByWrongParticipant] =
                    MissionEvaluationFailureReason.LastTrickWonByWrongParticipant,
                [MissionEvaluationFailureCode.LastTrickWonWithSpecialCard] =
                    MissionEvaluationFailureReason.LastTrickWonWithSpecialCard,
                [MissionEvaluationFailureCode.SpecialCardWinningOrderViolated] =
                    MissionEvaluationFailureReason.SpecialCardWinningOrderViolated,
                [MissionEvaluationFailureCode.HeartNineOwnerUnidentified] =
                    MissionEvaluationFailureReason.HeartNineOwnerUnidentified,
                [MissionEvaluationFailureCode.HeartCapturedByWrongParticipant] =
                    MissionEvaluationFailureReason.HeartCapturedByWrongParticipant,
                [MissionEvaluationFailureCode.HeartCardsNotAllCaptured] =
                    MissionEvaluationFailureReason.HeartCardsNotAllCaptured,
                [MissionEvaluationFailureCode.TrickDistributionUnassigned] =
                    MissionEvaluationFailureReason.TrickDistributionUnassigned,
                [MissionEvaluationFailureCode.InitialTricksWonByWrongParticipant] =
                    MissionEvaluationFailureReason.InitialTricksWonByWrongParticipant,
                [MissionEvaluationFailureCode.InitialTrickWinnerWonExtra] =
                    MissionEvaluationFailureReason.InitialTrickWinnerWonExtra,
                [MissionEvaluationFailureCode.FinalTrickWinnerWonEarly] =
                    MissionEvaluationFailureReason.FinalTrickWinnerWonEarly,
                [MissionEvaluationFailureCode.FinalTrickWonByWrongParticipant] =
                    MissionEvaluationFailureReason.FinalTrickWonByWrongParticipant,
                [MissionEvaluationFailureCode.RemainingParticipantWonNoTrick] =
                    MissionEvaluationFailureReason.RemainingParticipantWonNoTrick,
                [MissionEvaluationFailureCode.SpecialMissionConstraint] =
                    MissionEvaluationFailureReason.SpecialMissionConstraint
            };

        internal static MissionObjectiveStatus MapObjectiveStatus(ObjectiveStatus objectiveStatus)
        {
            MissionObjectiveStatus mappedValue;
            switch (objectiveStatus)
            {
                case ObjectiveStatus.Pending:
                    mappedValue = MissionObjectiveStatus.Pending;
                    break;
                case ObjectiveStatus.Completed:
                    mappedValue = MissionObjectiveStatus.Completed;
                    break;
                case ObjectiveStatus.Failed:
                    mappedValue = MissionObjectiveStatus.Failed;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(objectiveStatus));
            }
            return mappedValue;
        }

        internal static MissionAttemptEvaluationStatus MapAttemptStatus(MissionAttemptStatus attemptStatus)
        {
            MissionAttemptEvaluationStatus mappedValue;
            switch (attemptStatus)
            {
                case MissionAttemptStatus.InProgress:
                    mappedValue = MissionAttemptEvaluationStatus.InProgress;
                    break;
                case MissionAttemptStatus.Succeeded:
                    mappedValue = MissionAttemptEvaluationStatus.Succeeded;
                    break;
                case MissionAttemptStatus.Failed:
                    mappedValue = MissionAttemptEvaluationStatus.Failed;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(attemptStatus));
            }
            return mappedValue;
        }

        internal static MissionEvaluationFailureReason MapFailureReason(MissionEvaluationFailureCode failureCode)
        {
            if (!FailureReasons.TryGetValue(failureCode, out MissionEvaluationFailureReason mappedValue))
            {
                throw new ArgumentOutOfRangeException(nameof(failureCode));
            }
            return mappedValue;
        }
    }
}
