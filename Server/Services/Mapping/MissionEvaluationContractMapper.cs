using System;
using AppModels = Application.Models;
using Contract = Services.DataContracts;

namespace Services.Mapping
{
    /// <summary>Maps application evaluation values explicitly to stable WCF contracts.</summary>
    internal static class MissionEvaluationContractMapper
    {
        internal static Contract.MissionObjectiveStatus MapObjectiveStatus(
            AppModels.MissionObjectiveStatus objectiveStatus)
        {
            Contract.MissionObjectiveStatus mappedValue;
            switch (objectiveStatus)
            {
                case AppModels.MissionObjectiveStatus.Pending:
                    mappedValue = Contract.MissionObjectiveStatus.Pending;
                    break;
                case AppModels.MissionObjectiveStatus.Completed:
                    mappedValue = Contract.MissionObjectiveStatus.Completed;
                    break;
                case AppModels.MissionObjectiveStatus.Failed:
                    mappedValue = Contract.MissionObjectiveStatus.Failed;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(objectiveStatus));
            }
            return mappedValue;
        }

        internal static Contract.MissionAttemptEvaluationStatus MapAttemptStatus(
            AppModels.MissionAttemptEvaluationStatus attemptStatus)
        {
            Contract.MissionAttemptEvaluationStatus mappedValue;
            switch (attemptStatus)
            {
                case AppModels.MissionAttemptEvaluationStatus.NotEvaluated:
                    mappedValue = Contract.MissionAttemptEvaluationStatus.NotEvaluated;
                    break;
                case AppModels.MissionAttemptEvaluationStatus.InProgress:
                    mappedValue = Contract.MissionAttemptEvaluationStatus.InProgress;
                    break;
                case AppModels.MissionAttemptEvaluationStatus.Succeeded:
                    mappedValue = Contract.MissionAttemptEvaluationStatus.Succeeded;
                    break;
                case AppModels.MissionAttemptEvaluationStatus.Failed:
                    mappedValue = Contract.MissionAttemptEvaluationStatus.Failed;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(attemptStatus));
            }
            return mappedValue;
        }

        internal static Contract.MissionEvaluationFailureReason MapFailureReason(
            AppModels.MissionEvaluationFailureReason failureReason)
        {
            Contract.MissionEvaluationFailureReason mappedValue;
            switch (failureReason)
            {
                case AppModels.MissionEvaluationFailureReason.None:
                    mappedValue = Contract.MissionEvaluationFailureReason.None;
                    break;
                case AppModels.MissionEvaluationFailureReason.ObjectiveCapturedByWrongSeat:
                    mappedValue = Contract.MissionEvaluationFailureReason.ObjectiveCapturedByWrongSeat;
                    break;
                case AppModels.MissionEvaluationFailureReason.MultipleOrderedTokensInSameTrick:
                    mappedValue = Contract.MissionEvaluationFailureReason.MultipleOrderedTokensInSameTrick;
                    break;
                case AppModels.MissionEvaluationFailureReason.MultipleArrowTokensInSameTrick:
                    mappedValue = Contract.MissionEvaluationFailureReason.MultipleArrowTokensInSameTrick;
                    break;
                case AppModels.MissionEvaluationFailureReason.OmegaSimultaneousCompletion:
                    mappedValue = Contract.MissionEvaluationFailureReason.OmegaSimultaneousCompletion;
                    break;
                case AppModels.MissionEvaluationFailureReason.PrecedingOrderTokenNotCompleted:
                    mappedValue = Contract.MissionEvaluationFailureReason.PrecedingOrderTokenNotCompleted;
                    break;
                case AppModels.MissionEvaluationFailureReason.PrecedingArrowTokenNotCompleted:
                    mappedValue = Contract.MissionEvaluationFailureReason.PrecedingArrowTokenNotCompleted;
                    break;
                case AppModels.MissionEvaluationFailureReason.OmegaObjectiveNotCompletedLast:
                    mappedValue = Contract.MissionEvaluationFailureReason.OmegaObjectiveNotCompletedLast;
                    break;
                case AppModels.MissionEvaluationFailureReason.ObjectivesIncompleteAtMissionEnd:
                    mappedValue = Contract.MissionEvaluationFailureReason.ObjectivesIncompleteAtMissionEnd;
                    break;
                case AppModels.MissionEvaluationFailureReason.Mission48OmegaNotInLastTrick:
                    mappedValue = Contract.MissionEvaluationFailureReason.Mission48OmegaNotInLastTrick;
                    break;
                case AppModels.MissionEvaluationFailureReason.Mission48PendingNonOmegaBeforeLastTrick:
                    mappedValue = Contract.MissionEvaluationFailureReason.Mission48PendingNonOmegaBeforeLastTrick;
                    break;
                case AppModels.MissionEvaluationFailureReason.SpecialMissionConstraint:
                    mappedValue = Contract.MissionEvaluationFailureReason.SpecialMissionConstraint;
                    break;
                case AppModels.MissionEvaluationFailureReason.AllParticipantsWonAtLeastOneTrick:
                    mappedValue = Contract.MissionEvaluationFailureReason.AllParticipantsWonAtLeastOneTrick;
                    break;
                case AppModels.MissionEvaluationFailureReason.NormalOneDidNotWinTrick:
                    mappedValue = Contract.MissionEvaluationFailureReason.NormalOneDidNotWinTrick;
                    break;
                case AppModels.MissionEvaluationFailureReason.SpecialCardLostTrick:
                    mappedValue = Contract.MissionEvaluationFailureReason.SpecialCardLostTrick;
                    break;
                case AppModels.MissionEvaluationFailureReason.SpecialCardsDidNotWinAllRequiredTricks:
                    mappedValue = Contract.MissionEvaluationFailureReason.SpecialCardsDidNotWinAllRequiredTricks;
                    break;
                case AppModels.MissionEvaluationFailureReason.NormalNineWonTrick:
                    mappedValue = Contract.MissionEvaluationFailureReason.NormalNineWonTrick;
                    break;
                case AppModels.MissionEvaluationFailureReason.InsufficientNormalOneWinningTricks:
                    mappedValue = Contract.MissionEvaluationFailureReason.InsufficientNormalOneWinningTricks;
                    break;
                case AppModels.MissionEvaluationFailureReason.WonTrickDifferenceExceeded:
                    mappedValue = Contract.MissionEvaluationFailureReason.WonTrickDifferenceExceeded;
                    break;
                case AppModels.MissionEvaluationFailureReason.SingleTrickWinnerUnassigned:
                    mappedValue = Contract.MissionEvaluationFailureReason.SingleTrickWinnerUnassigned;
                    break;
                case AppModels.MissionEvaluationFailureReason.SelectedParticipantWonWithSpecialCard:
                    mappedValue = Contract.MissionEvaluationFailureReason.SelectedParticipantWonWithSpecialCard;
                    break;
                case AppModels.MissionEvaluationFailureReason.SelectedParticipantWonMultipleTricks:
                    mappedValue = Contract.MissionEvaluationFailureReason.SelectedParticipantWonMultipleTricks;
                    break;
                case AppModels.MissionEvaluationFailureReason.SelectedParticipantDidNotWinExactlyOneTrick:
                    mappedValue = Contract.MissionEvaluationFailureReason.SelectedParticipantDidNotWinExactlyOneTrick;
                    break;
                case AppModels.MissionEvaluationFailureReason.CaptainDidNotWinFirstTrick:
                    mappedValue = Contract.MissionEvaluationFailureReason.CaptainDidNotWinFirstTrick;
                    break;
                case AppModels.MissionEvaluationFailureReason.CaptainDidNotWinLastTrick:
                    mappedValue = Contract.MissionEvaluationFailureReason.CaptainDidNotWinLastTrick;
                    break;
                case AppModels.MissionEvaluationFailureReason.FirstAndLastWinnerUnassigned:
                    mappedValue = Contract.MissionEvaluationFailureReason.FirstAndLastWinnerUnassigned;
                    break;
                case AppModels.MissionEvaluationFailureReason.FirstTrickWonByWrongParticipant:
                    mappedValue = Contract.MissionEvaluationFailureReason.FirstTrickWonByWrongParticipant;
                    break;
                case AppModels.MissionEvaluationFailureReason.FirstTrickWonWithSpecialCard:
                    mappedValue = Contract.MissionEvaluationFailureReason.FirstTrickWonWithSpecialCard;
                    break;
                case AppModels.MissionEvaluationFailureReason.IntermediateTrickWonBySelectedParticipant:
                    mappedValue = Contract.MissionEvaluationFailureReason.IntermediateTrickWonBySelectedParticipant;
                    break;
                case AppModels.MissionEvaluationFailureReason.LastTrickWonByWrongParticipant:
                    mappedValue = Contract.MissionEvaluationFailureReason.LastTrickWonByWrongParticipant;
                    break;
                case AppModels.MissionEvaluationFailureReason.LastTrickWonWithSpecialCard:
                    mappedValue = Contract.MissionEvaluationFailureReason.LastTrickWonWithSpecialCard;
                    break;
                case AppModels.MissionEvaluationFailureReason.SpecialCardWinningOrderViolated:
                    mappedValue = Contract.MissionEvaluationFailureReason.SpecialCardWinningOrderViolated;
                    break;
                case AppModels.MissionEvaluationFailureReason.HeartNineOwnerUnidentified:
                    mappedValue = Contract.MissionEvaluationFailureReason.HeartNineOwnerUnidentified;
                    break;
                case AppModels.MissionEvaluationFailureReason.HeartCapturedByWrongParticipant:
                    mappedValue = Contract.MissionEvaluationFailureReason.HeartCapturedByWrongParticipant;
                    break;
                case AppModels.MissionEvaluationFailureReason.HeartCardsNotAllCaptured:
                    mappedValue = Contract.MissionEvaluationFailureReason.HeartCardsNotAllCaptured;
                    break;
                case AppModels.MissionEvaluationFailureReason.TrickDistributionUnassigned:
                    mappedValue = Contract.MissionEvaluationFailureReason.TrickDistributionUnassigned;
                    break;
                case AppModels.MissionEvaluationFailureReason.InitialTricksWonByWrongParticipant:
                    mappedValue = Contract.MissionEvaluationFailureReason.InitialTricksWonByWrongParticipant;
                    break;
                case AppModels.MissionEvaluationFailureReason.InitialTrickWinnerWonExtra:
                    mappedValue = Contract.MissionEvaluationFailureReason.InitialTrickWinnerWonExtra;
                    break;
                case AppModels.MissionEvaluationFailureReason.FinalTrickWinnerWonEarly:
                    mappedValue = Contract.MissionEvaluationFailureReason.FinalTrickWinnerWonEarly;
                    break;
                case AppModels.MissionEvaluationFailureReason.FinalTrickWonByWrongParticipant:
                    mappedValue = Contract.MissionEvaluationFailureReason.FinalTrickWonByWrongParticipant;
                    break;
                case AppModels.MissionEvaluationFailureReason.RemainingParticipantWonNoTrick:
                    mappedValue = Contract.MissionEvaluationFailureReason.RemainingParticipantWonNoTrick;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(failureReason));
            }
            return mappedValue;
        }
    }
}
