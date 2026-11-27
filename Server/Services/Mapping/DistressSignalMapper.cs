using System;
using System.Collections.Generic;
using Application.Models;
using Domain;
using Services.DataContracts;
using TrickTakingMissions.Rules.Enums;
using AppActionType = Application.Models.DistressSignalActionType;
using ContractActionType = Services.DataContracts.DistressSignalActionType;
using ContractDirection = Services.DataContracts.DistressPassDirection;

namespace Services.Mapping
{
    internal static class DistressSignalMapper
    {
        private static readonly IReadOnlyDictionary<ContractActionType, AppActionType> ActionTypesByContract =
            new Dictionary<ContractActionType, AppActionType>
            {
                { ContractActionType.None, AppActionType.None },
                { ContractActionType.ProposeUsage, AppActionType.ProposeUsage },
                { ContractActionType.VoteUsage, AppActionType.VoteUsage },
                { ContractActionType.VoteDirection, AppActionType.VoteDirection },
                { ContractActionType.SubmitPassCard, AppActionType.SubmitPassCard },
                { ContractActionType.CancelProposal, AppActionType.CancelProposal }
            };

        private static readonly IReadOnlyDictionary<ContractDirection, PassDirection> DirectionsByContract =
            new Dictionary<ContractDirection, PassDirection>
            {
                { ContractDirection.None, PassDirection.None },
                { ContractDirection.Left, PassDirection.Left },
                { ContractDirection.Right, PassDirection.Right }
            };

        private static readonly IReadOnlyDictionary<DistressSignalRejection, DistressSignalFailureReason>
            FailuresByRejection = new Dictionary<DistressSignalRejection, DistressSignalFailureReason>
            {
                { DistressSignalRejection.None, DistressSignalFailureReason.None },
                { DistressSignalRejection.InvalidSubmission, DistressSignalFailureReason.InvalidSubmission },
                { DistressSignalRejection.MatchUnavailable, DistressSignalFailureReason.MatchUnavailable },
                { DistressSignalRejection.ParticipantNotAllowed, DistressSignalFailureReason.ParticipantNotAllowed },
                { DistressSignalRejection.WrongMissionAttempt, DistressSignalFailureReason.WrongMissionAttempt },
                {
                    DistressSignalRejection.MissionPreparationRequired,
                    DistressSignalFailureReason.MissionPreparationRequired
                },
                {
                    DistressSignalRejection.MissionAttemptFinished,
                    DistressSignalFailureReason.MissionAttemptFinished
                },
                { DistressSignalRejection.DistressAlreadyUsed, DistressSignalFailureReason.DistressAlreadyUsed },
                { DistressSignalRejection.TrickAlreadyStarted, DistressSignalFailureReason.TrickAlreadyStarted },
                { DistressSignalRejection.RadioAlreadyUsed, DistressSignalFailureReason.RadioAlreadyUsed },
                { DistressSignalRejection.CardNotInHand, DistressSignalFailureReason.CardNotInHand },
                { DistressSignalRejection.SpecialCardNotAllowed, DistressSignalFailureReason.SpecialCardNotAllowed },
                { DistressSignalRejection.InvalidStepTransition, DistressSignalFailureReason.InvalidStepTransition },
                { DistressSignalRejection.OperationUnavailable, DistressSignalFailureReason.OperationUnavailable }
            };

        internal static DistressSignalRequest MapSubmission(DistressSignalSubmission submission)
        {
            DirectionsByContract.TryGetValue(submission.SelectedDirection, out PassDirection selectedDirection);
            return new DistressSignalRequest
            {
                MatchId = submission.MatchId,
                LobbyCode = submission.LobbyCode,
                MissionAttemptId = submission.MissionAttemptId,
                CardIdToPass = submission.CardIdToPass,
                SelectedDirection = selectedDirection,
                IsVoteAccepted = submission.IsVoteAccepted,
                ActionType = MapEnum(submission.ActionType, ActionTypesByContract)
            };
        }

        internal static DistressSignalFailureReason MapRejection(DistressSignalRejection rejection)
        {
            return FailuresByRejection.TryGetValue(rejection, out DistressSignalFailureReason reason)
                ? reason
                : DistressSignalFailureReason.InvalidSubmission;
        }

        private static TTarget MapEnum<TSource, TTarget>(TSource sourceValue, IReadOnlyDictionary<TSource, TTarget>
            mappings) where TSource : struct, Enum where TTarget : struct, Enum
        {
            if (!mappings.TryGetValue(sourceValue, out TTarget mappedValue))
            {
                throw new ArgumentOutOfRangeException(nameof(sourceValue));
            }

            return mappedValue;
        }
    }
}
