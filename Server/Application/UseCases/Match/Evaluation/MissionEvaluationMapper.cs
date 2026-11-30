using System;
using Application.Models;
using Domain;
using TrickTakingMissions.Rules.Enums;

namespace Application.UseCases
{
    /// <summary>Maps domain evaluation values to application snapshots without referencing WCF.</summary>
    internal static class MissionEvaluationMapper
    {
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
            MissionEvaluationFailureReason mappedValue;
            switch (failureCode)
            {
                case MissionEvaluationFailureCode.None:
                    mappedValue = MissionEvaluationFailureReason.None;
                    break;
                case MissionEvaluationFailureCode.ObjectiveCapturedByWrongSeat:
                    mappedValue = MissionEvaluationFailureReason.ObjectiveCapturedByWrongSeat;
                    break;
                case MissionEvaluationFailureCode.MultipleOrderedTokensInSameTrick:
                    mappedValue = MissionEvaluationFailureReason.MultipleOrderedTokensInSameTrick;
                    break;
                case MissionEvaluationFailureCode.MultipleArrowTokensInSameTrick:
                    mappedValue = MissionEvaluationFailureReason.MultipleArrowTokensInSameTrick;
                    break;
                case MissionEvaluationFailureCode.OmegaSimultaneousCompletion:
                    mappedValue = MissionEvaluationFailureReason.OmegaSimultaneousCompletion;
                    break;
                case MissionEvaluationFailureCode.PrecedingOrderTokenNotCompleted:
                    mappedValue = MissionEvaluationFailureReason.PrecedingOrderTokenNotCompleted;
                    break;
                case MissionEvaluationFailureCode.PrecedingArrowTokenNotCompleted:
                    mappedValue = MissionEvaluationFailureReason.PrecedingArrowTokenNotCompleted;
                    break;
                case MissionEvaluationFailureCode.OmegaObjectiveNotCompletedLast:
                    mappedValue = MissionEvaluationFailureReason.OmegaObjectiveNotCompletedLast;
                    break;
                case MissionEvaluationFailureCode.ObjectivesIncompleteAtMissionEnd:
                    mappedValue = MissionEvaluationFailureReason.ObjectivesIncompleteAtMissionEnd;
                    break;
                case MissionEvaluationFailureCode.Mission48OmegaNotInLastTrick:
                    mappedValue = MissionEvaluationFailureReason.Mission48OmegaNotInLastTrick;
                    break;
                case MissionEvaluationFailureCode.Mission48PendingNonOmegaBeforeLastTrick:
                    mappedValue = MissionEvaluationFailureReason.Mission48PendingNonOmegaBeforeLastTrick;
                    break;
                case MissionEvaluationFailureCode.NormalOneDidNotWinTrick:
                    mappedValue = MissionEvaluationFailureReason.NormalOneDidNotWinTrick;
                    break;
                case MissionEvaluationFailureCode.SpecialCardLostTrick:
                    mappedValue = MissionEvaluationFailureReason.SpecialCardLostTrick;
                    break;
                case MissionEvaluationFailureCode.SpecialCardsDidNotWinAllRequiredTricks:
                    mappedValue = MissionEvaluationFailureReason.SpecialCardsDidNotWinAllRequiredTricks;
                    break;
                case MissionEvaluationFailureCode.NormalNineWonTrick:
                    mappedValue = MissionEvaluationFailureReason.NormalNineWonTrick;
                    break;
                case MissionEvaluationFailureCode.AllParticipantsWonAtLeastOneTrick:
                    mappedValue = MissionEvaluationFailureReason.AllParticipantsWonAtLeastOneTrick;
                    break;
                case MissionEvaluationFailureCode.InsufficientNormalOneWinningTricks:
                    mappedValue = MissionEvaluationFailureReason.InsufficientNormalOneWinningTricks;
                    break;
                case MissionEvaluationFailureCode.WonTrickDifferenceExceeded:
                    mappedValue = MissionEvaluationFailureReason.WonTrickDifferenceExceeded;
                    break;
                case MissionEvaluationFailureCode.SingleTrickWinnerUnassigned:
                    mappedValue = MissionEvaluationFailureReason.SingleTrickWinnerUnassigned;
                    break;
                case MissionEvaluationFailureCode.SelectedParticipantWonWithSpecialCard:
                    mappedValue = MissionEvaluationFailureReason.SelectedParticipantWonWithSpecialCard;
                    break;
                case MissionEvaluationFailureCode.SelectedParticipantWonMultipleTricks:
                    mappedValue = MissionEvaluationFailureReason.SelectedParticipantWonMultipleTricks;
                    break;
                case MissionEvaluationFailureCode.SelectedParticipantDidNotWinExactlyOneTrick:
                    mappedValue = MissionEvaluationFailureReason.SelectedParticipantDidNotWinExactlyOneTrick;
                    break;
                case MissionEvaluationFailureCode.CaptainDidNotWinFirstTrick:
                    mappedValue = MissionEvaluationFailureReason.CaptainDidNotWinFirstTrick;
                    break;
                case MissionEvaluationFailureCode.CaptainDidNotWinLastTrick:
                    mappedValue = MissionEvaluationFailureReason.CaptainDidNotWinLastTrick;
                    break;
                case MissionEvaluationFailureCode.FirstAndLastWinnerUnassigned:
                    mappedValue = MissionEvaluationFailureReason.FirstAndLastWinnerUnassigned;
                    break;
                case MissionEvaluationFailureCode.FirstTrickWonByWrongParticipant:
                    mappedValue = MissionEvaluationFailureReason.FirstTrickWonByWrongParticipant;
                    break;
                case MissionEvaluationFailureCode.FirstTrickWonWithSpecialCard:
                    mappedValue = MissionEvaluationFailureReason.FirstTrickWonWithSpecialCard;
                    break;
                case MissionEvaluationFailureCode.IntermediateTrickWonBySelectedParticipant:
                    mappedValue = MissionEvaluationFailureReason.IntermediateTrickWonBySelectedParticipant;
                    break;
                case MissionEvaluationFailureCode.LastTrickWonByWrongParticipant:
                    mappedValue = MissionEvaluationFailureReason.LastTrickWonByWrongParticipant;
                    break;
                case MissionEvaluationFailureCode.LastTrickWonWithSpecialCard:
                    mappedValue = MissionEvaluationFailureReason.LastTrickWonWithSpecialCard;
                    break;
                case MissionEvaluationFailureCode.SpecialCardWinningOrderViolated:
                    mappedValue = MissionEvaluationFailureReason.SpecialCardWinningOrderViolated;
                    break;
                case MissionEvaluationFailureCode.HeartNineOwnerUnidentified:
                    mappedValue = MissionEvaluationFailureReason.HeartNineOwnerUnidentified;
                    break;
                case MissionEvaluationFailureCode.HeartCapturedByWrongParticipant:
                    mappedValue = MissionEvaluationFailureReason.HeartCapturedByWrongParticipant;
                    break;
                case MissionEvaluationFailureCode.HeartCardsNotAllCaptured:
                    mappedValue = MissionEvaluationFailureReason.HeartCardsNotAllCaptured;
                    break;
                case MissionEvaluationFailureCode.TrickDistributionUnassigned:
                    mappedValue = MissionEvaluationFailureReason.TrickDistributionUnassigned;
                    break;
                case MissionEvaluationFailureCode.InitialTricksWonByWrongParticipant:
                    mappedValue = MissionEvaluationFailureReason.InitialTricksWonByWrongParticipant;
                    break;
                case MissionEvaluationFailureCode.InitialTrickWinnerWonExtra:
                    mappedValue = MissionEvaluationFailureReason.InitialTrickWinnerWonExtra;
                    break;
                case MissionEvaluationFailureCode.FinalTrickWinnerWonEarly:
                    mappedValue = MissionEvaluationFailureReason.FinalTrickWinnerWonEarly;
                    break;
                case MissionEvaluationFailureCode.FinalTrickWonByWrongParticipant:
                    mappedValue = MissionEvaluationFailureReason.FinalTrickWonByWrongParticipant;
                    break;
                case MissionEvaluationFailureCode.RemainingParticipantWonNoTrick:
                    mappedValue = MissionEvaluationFailureReason.RemainingParticipantWonNoTrick;
                    break;
                case MissionEvaluationFailureCode.SpecialMissionConstraint:
                    mappedValue = MissionEvaluationFailureReason.SpecialMissionConstraint;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(failureCode));
            }
            return mappedValue;
        }
    }
}
