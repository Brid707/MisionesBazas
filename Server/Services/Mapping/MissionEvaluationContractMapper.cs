using System;
using System.Collections.Generic;
using AppModels = Application.Models;
using Contract = Services.DataContracts;

namespace Services.Mapping
{
    /// <summary>Maps application evaluation values explicitly to stable WCF contracts.</summary>
    internal static class MissionEvaluationContractMapper
    {
        private static readonly IReadOnlyDictionary<AppModels.MissionEvaluationFailureReason,
            Contract.MissionEvaluationFailureReason> EvaluationFailureReasons =
            new Dictionary<AppModels.MissionEvaluationFailureReason, Contract.MissionEvaluationFailureReason>
            {
                { AppModels.MissionEvaluationFailureReason.None, Contract.MissionEvaluationFailureReason.None },
                {
                    AppModels.MissionEvaluationFailureReason.ObjectiveCapturedByWrongSeat,
                    Contract.MissionEvaluationFailureReason.ObjectiveCapturedByWrongSeat
                },
                {
                    AppModels.MissionEvaluationFailureReason.MultipleOrderedTokensInSameTrick,
                    Contract.MissionEvaluationFailureReason.MultipleOrderedTokensInSameTrick
                },
                {
                    AppModels.MissionEvaluationFailureReason.MultipleArrowTokensInSameTrick,
                    Contract.MissionEvaluationFailureReason.MultipleArrowTokensInSameTrick
                },
                {
                    AppModels.MissionEvaluationFailureReason.OmegaSimultaneousCompletion,
                    Contract.MissionEvaluationFailureReason.OmegaSimultaneousCompletion
                },
                {
                    AppModels.MissionEvaluationFailureReason.PrecedingOrderTokenNotCompleted,
                    Contract.MissionEvaluationFailureReason.PrecedingOrderTokenNotCompleted
                },
                {
                    AppModels.MissionEvaluationFailureReason.PrecedingArrowTokenNotCompleted,
                    Contract.MissionEvaluationFailureReason.PrecedingArrowTokenNotCompleted
                },
                {
                    AppModels.MissionEvaluationFailureReason.OmegaObjectiveNotCompletedLast,
                    Contract.MissionEvaluationFailureReason.OmegaObjectiveNotCompletedLast
                },
                {
                    AppModels.MissionEvaluationFailureReason.ObjectivesIncompleteAtMissionEnd,
                    Contract.MissionEvaluationFailureReason.ObjectivesIncompleteAtMissionEnd
                },
                {
                    AppModels.MissionEvaluationFailureReason.Mission48OmegaNotInLastTrick,
                    Contract.MissionEvaluationFailureReason.Mission48OmegaNotInLastTrick
                },
                {
                    AppModels.MissionEvaluationFailureReason.Mission48PendingNonOmegaBeforeLastTrick,
                    Contract.MissionEvaluationFailureReason.Mission48PendingNonOmegaBeforeLastTrick
                },
                {
                    AppModels.MissionEvaluationFailureReason.SpecialMissionConstraint,
                    Contract.MissionEvaluationFailureReason.SpecialMissionConstraint
                },
                {
                    AppModels.MissionEvaluationFailureReason.AllParticipantsWonAtLeastOneTrick,
                    Contract.MissionEvaluationFailureReason.AllParticipantsWonAtLeastOneTrick
                },
                {
                    AppModels.MissionEvaluationFailureReason.NormalOneDidNotWinTrick,
                    Contract.MissionEvaluationFailureReason.NormalOneDidNotWinTrick
                },
                {
                    AppModels.MissionEvaluationFailureReason.SpecialCardLostTrick,
                    Contract.MissionEvaluationFailureReason.SpecialCardLostTrick
                },
                {
                    AppModels.MissionEvaluationFailureReason.SpecialCardsDidNotWinAllRequiredTricks,
                    Contract.MissionEvaluationFailureReason.SpecialCardsDidNotWinAllRequiredTricks
                },
                {
                    AppModels.MissionEvaluationFailureReason.NormalNineWonTrick,
                    Contract.MissionEvaluationFailureReason.NormalNineWonTrick
                },
                {
                    AppModels.MissionEvaluationFailureReason.InsufficientNormalOneWinningTricks,
                    Contract.MissionEvaluationFailureReason.InsufficientNormalOneWinningTricks
                },
                {
                    AppModels.MissionEvaluationFailureReason.WonTrickDifferenceExceeded,
                    Contract.MissionEvaluationFailureReason.WonTrickDifferenceExceeded
                },
                {
                    AppModels.MissionEvaluationFailureReason.SingleTrickWinnerUnassigned,
                    Contract.MissionEvaluationFailureReason.SingleTrickWinnerUnassigned
                },
                {
                    AppModels.MissionEvaluationFailureReason.SelectedParticipantWonWithSpecialCard,
                    Contract.MissionEvaluationFailureReason.SelectedParticipantWonWithSpecialCard
                },
                {
                    AppModels.MissionEvaluationFailureReason.SelectedParticipantWonMultipleTricks,
                    Contract.MissionEvaluationFailureReason.SelectedParticipantWonMultipleTricks
                },
                {
                    AppModels.MissionEvaluationFailureReason.SelectedParticipantDidNotWinExactlyOneTrick,
                    Contract.MissionEvaluationFailureReason.SelectedParticipantDidNotWinExactlyOneTrick
                },
                {
                    AppModels.MissionEvaluationFailureReason.CaptainDidNotWinFirstTrick,
                    Contract.MissionEvaluationFailureReason.CaptainDidNotWinFirstTrick
                },
                {
                    AppModels.MissionEvaluationFailureReason.CaptainDidNotWinLastTrick,
                    Contract.MissionEvaluationFailureReason.CaptainDidNotWinLastTrick
                },
                {
                    AppModels.MissionEvaluationFailureReason.FirstAndLastWinnerUnassigned,
                    Contract.MissionEvaluationFailureReason.FirstAndLastWinnerUnassigned
                },
                {
                    AppModels.MissionEvaluationFailureReason.FirstTrickWonByWrongParticipant,
                    Contract.MissionEvaluationFailureReason.FirstTrickWonByWrongParticipant
                },
                {
                    AppModels.MissionEvaluationFailureReason.FirstTrickWonWithSpecialCard,
                    Contract.MissionEvaluationFailureReason.FirstTrickWonWithSpecialCard
                },
                {
                    AppModels.MissionEvaluationFailureReason.IntermediateTrickWonBySelectedParticipant,
                    Contract.MissionEvaluationFailureReason.IntermediateTrickWonBySelectedParticipant
                },
                {
                    AppModels.MissionEvaluationFailureReason.LastTrickWonByWrongParticipant,
                    Contract.MissionEvaluationFailureReason.LastTrickWonByWrongParticipant
                },
                {
                    AppModels.MissionEvaluationFailureReason.LastTrickWonWithSpecialCard,
                    Contract.MissionEvaluationFailureReason.LastTrickWonWithSpecialCard
                },
                {
                    AppModels.MissionEvaluationFailureReason.SpecialCardWinningOrderViolated,
                    Contract.MissionEvaluationFailureReason.SpecialCardWinningOrderViolated
                },
                {
                    AppModels.MissionEvaluationFailureReason.HeartNineOwnerUnidentified,
                    Contract.MissionEvaluationFailureReason.HeartNineOwnerUnidentified
                },
                {
                    AppModels.MissionEvaluationFailureReason.HeartCapturedByWrongParticipant,
                    Contract.MissionEvaluationFailureReason.HeartCapturedByWrongParticipant
                },
                {
                    AppModels.MissionEvaluationFailureReason.HeartCardsNotAllCaptured,
                    Contract.MissionEvaluationFailureReason.HeartCardsNotAllCaptured
                },
                {
                    AppModels.MissionEvaluationFailureReason.TrickDistributionUnassigned,
                    Contract.MissionEvaluationFailureReason.TrickDistributionUnassigned
                },
                {
                    AppModels.MissionEvaluationFailureReason.InitialTricksWonByWrongParticipant,
                    Contract.MissionEvaluationFailureReason.InitialTricksWonByWrongParticipant
                },
                {
                    AppModels.MissionEvaluationFailureReason.InitialTrickWinnerWonExtra,
                    Contract.MissionEvaluationFailureReason.InitialTrickWinnerWonExtra
                },
                {
                    AppModels.MissionEvaluationFailureReason.FinalTrickWinnerWonEarly,
                    Contract.MissionEvaluationFailureReason.FinalTrickWinnerWonEarly
                },
                {
                    AppModels.MissionEvaluationFailureReason.FinalTrickWonByWrongParticipant,
                    Contract.MissionEvaluationFailureReason.FinalTrickWonByWrongParticipant
                },
                {
                    AppModels.MissionEvaluationFailureReason.RemainingParticipantWonNoTrick,
                    Contract.MissionEvaluationFailureReason.RemainingParticipantWonNoTrick
                }
            };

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
            return ContractEnumMapper.MapEnum(failureReason, EvaluationFailureReasons);
        }
    }
}
