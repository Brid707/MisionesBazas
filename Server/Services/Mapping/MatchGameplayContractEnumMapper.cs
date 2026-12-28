using System;
using System.Collections.Generic;
using AppModels = Application.Models;
using Contract = Services.DataContracts;

namespace Services.Mapping
{
    /// <summary>Maps application gameplay enum values explicitly to their public WCF counterparts.</summary>
    internal static class MatchGameplayContractEnumMapper
    {
        private static readonly IReadOnlyDictionary<AppModels.MatchRejectionReason,
            Contract.MatchRejectionReason> MatchRejectionReasons =
            new Dictionary<AppModels.MatchRejectionReason, Contract.MatchRejectionReason>
            {
                { AppModels.MatchRejectionReason.None, Contract.MatchRejectionReason.None },
                { AppModels.MatchRejectionReason.MatchUnavailable, Contract.MatchRejectionReason.MatchUnavailable },
                {
                    AppModels.MatchRejectionReason.ParticipantNotAllowed,
                    Contract.MatchRejectionReason.ParticipantNotAllowed
                },
                { AppModels.MatchRejectionReason.InvalidSubmission, Contract.MatchRejectionReason.InvalidSubmission },
                {
                    AppModels.MatchRejectionReason.SubmissionIdentityReused,
                    Contract.MatchRejectionReason.SubmissionIdentityReused
                },
                { AppModels.MatchRejectionReason.StaleMatchState, Contract.MatchRejectionReason.StaleMatchState },
                { AppModels.MatchRejectionReason.NotPlayerTurn, Contract.MatchRejectionReason.NotPlayerTurn },
                { AppModels.MatchRejectionReason.CardNotInHand, Contract.MatchRejectionReason.CardNotInHand },
                { AppModels.MatchRejectionReason.MustFollowLeadSuit, Contract.MatchRejectionReason.MustFollowLeadSuit },
                { AppModels.MatchRejectionReason.DealCompleted, Contract.MatchRejectionReason.DealCompleted },
                {
                    AppModels.MatchRejectionReason.SubmissionCapacityReached,
                    Contract.MatchRejectionReason.SubmissionCapacityReached
                },
                {
                    AppModels.MatchRejectionReason.MissionPreparationRequired,
                    Contract.MatchRejectionReason.MissionPreparationRequired
                },
                {
                    AppModels.MatchRejectionReason.MissionAttemptFinished,
                    Contract.MatchRejectionReason.MissionAttemptFinished
                },
                {
                    AppModels.MatchRejectionReason.WrongMissionAttempt,
                    Contract.MatchRejectionReason.WrongMissionAttempt
                }
            };

        private static readonly IReadOnlyDictionary<AppModels.MissionObjectiveToken,
            Contract.MissionObjectiveToken> MissionObjectiveTokens =
            new Dictionary<AppModels.MissionObjectiveToken, Contract.MissionObjectiveToken>
            {
                { AppModels.MissionObjectiveToken.None, Contract.MissionObjectiveToken.None },
                { AppModels.MissionObjectiveToken.OrderOne, Contract.MissionObjectiveToken.OrderOne },
                { AppModels.MissionObjectiveToken.OrderTwo, Contract.MissionObjectiveToken.OrderTwo },
                { AppModels.MissionObjectiveToken.OrderThree, Contract.MissionObjectiveToken.OrderThree },
                { AppModels.MissionObjectiveToken.OrderFour, Contract.MissionObjectiveToken.OrderFour },
                { AppModels.MissionObjectiveToken.OrderFive, Contract.MissionObjectiveToken.OrderFive },
                { AppModels.MissionObjectiveToken.ArrowOne, Contract.MissionObjectiveToken.ArrowOne },
                { AppModels.MissionObjectiveToken.ArrowTwo, Contract.MissionObjectiveToken.ArrowTwo },
                { AppModels.MissionObjectiveToken.ArrowThree, Contract.MissionObjectiveToken.ArrowThree },
                { AppModels.MissionObjectiveToken.ArrowFour, Contract.MissionObjectiveToken.ArrowFour },
                { AppModels.MissionObjectiveToken.Omega, Contract.MissionObjectiveToken.Omega }
            };

        private static readonly IReadOnlyDictionary<AppModels.RadioCommunicationFailureReason,
            Contract.RadioCommunicationFailureReason> RadioFailureReasons =
            new Dictionary<AppModels.RadioCommunicationFailureReason, Contract.RadioCommunicationFailureReason>
            {
                { AppModels.RadioCommunicationFailureReason.None, Contract.RadioCommunicationFailureReason.None },
                {
                    AppModels.RadioCommunicationFailureReason.InvalidSubmission,
                    Contract.RadioCommunicationFailureReason.InvalidSubmission
                },
                {
                    AppModels.RadioCommunicationFailureReason.MatchUnavailable,
                    Contract.RadioCommunicationFailureReason.MatchUnavailable
                },
                {
                    AppModels.RadioCommunicationFailureReason.ParticipantNotAllowed,
                    Contract.RadioCommunicationFailureReason.ParticipantNotAllowed
                },
                {
                    AppModels.RadioCommunicationFailureReason.WrongMissionAttempt,
                    Contract.RadioCommunicationFailureReason.WrongMissionAttempt
                },
                {
                    AppModels.RadioCommunicationFailureReason.SubmissionIdentityReused,
                    Contract.RadioCommunicationFailureReason.SubmissionIdentityReused
                },
                {
                    AppModels.RadioCommunicationFailureReason.StaleMatchState,
                    Contract.RadioCommunicationFailureReason.StaleMatchState
                },
                {
                    AppModels.RadioCommunicationFailureReason.MissionPreparationRequired,
                    Contract.RadioCommunicationFailureReason.MissionPreparationRequired
                },
                {
                    AppModels.RadioCommunicationFailureReason.MissionAttemptFinished,
                    Contract.RadioCommunicationFailureReason.MissionAttemptFinished
                },
                {
                    AppModels.RadioCommunicationFailureReason.CardNotInHand,
                    Contract.RadioCommunicationFailureReason.CardNotInHand
                },
                {
                    AppModels.RadioCommunicationFailureReason.SpecialCardNotAllowed,
                    Contract.RadioCommunicationFailureReason.SpecialCardNotAllowed
                },
                {
                    AppModels.RadioCommunicationFailureReason.AlreadyCommunicatedThisAttempt,
                    Contract.RadioCommunicationFailureReason.AlreadyCommunicatedThisAttempt
                },
                {
                    AppModels.RadioCommunicationFailureReason.CannotCommunicateDuringActiveTrick,
                    Contract.RadioCommunicationFailureReason.CannotCommunicateDuringActiveTrick
                },
                {
                    AppModels.RadioCommunicationFailureReason.InvalidTokenPositionForCard,
                    Contract.RadioCommunicationFailureReason.InvalidTokenPositionForCard
                },
                {
                    AppModels.RadioCommunicationFailureReason.RequestLimitReached,
                    Contract.RadioCommunicationFailureReason.RequestLimitReached
                },
                {
                    AppModels.RadioCommunicationFailureReason.OperationUnavailable,
                    Contract.RadioCommunicationFailureReason.OperationUnavailable
                },
                {
                    AppModels.RadioCommunicationFailureReason.DisruptedUntilTrick,
                    Contract.RadioCommunicationFailureReason.DisruptedUntilTrick
                },
                {
                    AppModels.RadioCommunicationFailureReason.SilencedByCaptain,
                    Contract.RadioCommunicationFailureReason.SilencedByCaptain
                }
            };

        internal static Contract.MatchRejectionReason MapMatchRejectionReason(
            AppModels.MatchRejectionReason rejectionReason)
        {
            return ContractEnumMapper.MapEnum(rejectionReason, MatchRejectionReasons);
        }

        internal static Contract.RadioCommunicationMode MapRadioCommunicationMode(
            AppModels.RadioCommunicationMode radioMode)
        {
            Contract.RadioCommunicationMode mappedValue;
            switch (radioMode)
            {
                case AppModels.RadioCommunicationMode.Standard:
                    mappedValue = Contract.RadioCommunicationMode.Standard;
                    break;
                case AppModels.RadioCommunicationMode.Interference:
                    mappedValue = Contract.RadioCommunicationMode.Interference;
                    break;
                case AppModels.RadioCommunicationMode.DisruptionUntilTrick2:
                    mappedValue = Contract.RadioCommunicationMode.DisruptionUntilTrick2;
                    break;
                case AppModels.RadioCommunicationMode.DisruptionUntilTrick3:
                    mappedValue = Contract.RadioCommunicationMode.DisruptionUntilTrick3;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(radioMode));
            }
            return mappedValue;
        }

        internal static Contract.MissionPreparationStage MapMissionPreparationStage(
            AppModels.MissionPreparationStage stage)
        {
            Contract.MissionPreparationStage mappedValue;
            switch (stage)
            {
                case AppModels.MissionPreparationStage.None:
                    mappedValue = Contract.MissionPreparationStage.None;
                    break;
                case AppModels.MissionPreparationStage.RoleSelection:
                    mappedValue = Contract.MissionPreparationStage.RoleSelection;
                    break;
                case AppModels.MissionPreparationStage.BlindResponses:
                    mappedValue = Contract.MissionPreparationStage.BlindResponses;
                    break;
                case AppModels.MissionPreparationStage.AssigneeSelection:
                    mappedValue = Contract.MissionPreparationStage.AssigneeSelection;
                    break;
                case AppModels.MissionPreparationStage.ObjectiveDrafting:
                    mappedValue = Contract.MissionPreparationStage.ObjectiveDrafting;
                    break;
                case AppModels.MissionPreparationStage.PlayingTricks:
                    mappedValue = Contract.MissionPreparationStage.PlayingTricks;
                    break;
                case AppModels.MissionPreparationStage.Finished:
                    mappedValue = Contract.MissionPreparationStage.Finished;
                    break;
                case AppModels.MissionPreparationStage.HeartNineIdentification:
                    mappedValue = Contract.MissionPreparationStage.HeartNineIdentification;
                    break;
                case AppModels.MissionPreparationStage.TrickDistributionSelection:
                    mappedValue = Contract.MissionPreparationStage.TrickDistributionSelection;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(stage));
            }
            return mappedValue;
        }

        internal static Contract.MissionObjectiveToken MapMissionObjectiveToken(AppModels.MissionObjectiveToken token)
        {
            return ContractEnumMapper.MapEnum(token, MissionObjectiveTokens);
        }

        internal static Contract.BlindObjectiveResponse MapBlindObjectiveResponse(
            AppModels.BlindObjectiveResponse response)
        {
            Contract.BlindObjectiveResponse mappedValue;
            switch (response)
            {
                case AppModels.BlindObjectiveResponse.Pending:
                    mappedValue = Contract.BlindObjectiveResponse.Pending;
                    break;
                case AppModels.BlindObjectiveResponse.Yes:
                    mappedValue = Contract.BlindObjectiveResponse.Yes;
                    break;
                case AppModels.BlindObjectiveResponse.No:
                    mappedValue = Contract.BlindObjectiveResponse.No;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(response));
            }
            return mappedValue;
        }

        internal static Contract.MissionRetryStatus MapMissionRetryStatus(AppModels.MissionRetryStatus status)
        {
            Contract.MissionRetryStatus mappedValue;
            switch (status)
            {
                case AppModels.MissionRetryStatus.Inactive:
                    mappedValue = Contract.MissionRetryStatus.Inactive;
                    break;
                case AppModels.MissionRetryStatus.WaitingForParticipants:
                    mappedValue = Contract.MissionRetryStatus.WaitingForParticipants;
                    break;
                case AppModels.MissionRetryStatus.CountingDown:
                    mappedValue = Contract.MissionRetryStatus.CountingDown;
                    break;
                case AppModels.MissionRetryStatus.Preparing:
                    mappedValue = Contract.MissionRetryStatus.Preparing;
                    break;
                case AppModels.MissionRetryStatus.PreparationFailed:
                    mappedValue = Contract.MissionRetryStatus.PreparationFailed;
                    break;
                case AppModels.MissionRetryStatus.AttemptLimitReached:
                    mappedValue = Contract.MissionRetryStatus.AttemptLimitReached;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(status));
            }
            return mappedValue;
        }

        internal static Contract.MissionTransitionStatus MapMissionTransitionStatus(
            AppModels.MissionTransitionStatus status)
        {
            Contract.MissionTransitionStatus mappedValue;
            switch (status)
            {
                case AppModels.MissionTransitionStatus.Inactive:
                    mappedValue = Contract.MissionTransitionStatus.Inactive;
                    break;
                case AppModels.MissionTransitionStatus.WaitingForParticipants:
                    mappedValue = Contract.MissionTransitionStatus.WaitingForParticipants;
                    break;
                case AppModels.MissionTransitionStatus.CountingDown:
                    mappedValue = Contract.MissionTransitionStatus.CountingDown;
                    break;
                case AppModels.MissionTransitionStatus.Preparing:
                    mappedValue = Contract.MissionTransitionStatus.Preparing;
                    break;
                case AppModels.MissionTransitionStatus.PreparationFailed:
                    mappedValue = Contract.MissionTransitionStatus.PreparationFailed;
                    break;
                case AppModels.MissionTransitionStatus.AttemptLimitReached:
                    mappedValue = Contract.MissionTransitionStatus.AttemptLimitReached;
                    break;
                case AppModels.MissionTransitionStatus.CampaignCompleted:
                    mappedValue = Contract.MissionTransitionStatus.CampaignCompleted;
                    break;
                case AppModels.MissionTransitionStatus.MissionUnavailable:
                    mappedValue = Contract.MissionTransitionStatus.MissionUnavailable;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(status));
            }
            return mappedValue;
        }

        internal static Contract.MissionTransitionKind MapMissionTransitionKind(AppModels.MissionTransitionKind kind)
        {
            Contract.MissionTransitionKind mappedValue;
            switch (kind)
            {
                case AppModels.MissionTransitionKind.None:
                    mappedValue = Contract.MissionTransitionKind.None;
                    break;
                case AppModels.MissionTransitionKind.RetryCurrentMission:
                    mappedValue = Contract.MissionTransitionKind.RetryCurrentMission;
                    break;
                case AppModels.MissionTransitionKind.AdvanceToNextMission:
                    mappedValue = Contract.MissionTransitionKind.AdvanceToNextMission;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind));
            }
            return mappedValue;
        }

        internal static Contract.RadioCommunicationMarker MapRadioCommunicationMarker(
            AppModels.RadioCommunicationMarker marker)
        {
            Contract.RadioCommunicationMarker mappedValue;
            switch (marker)
            {
                case AppModels.RadioCommunicationMarker.None:
                    mappedValue = Contract.RadioCommunicationMarker.None;
                    break;
                case AppModels.RadioCommunicationMarker.Highest:
                    mappedValue = Contract.RadioCommunicationMarker.Highest;
                    break;
                case AppModels.RadioCommunicationMarker.Only:
                    mappedValue = Contract.RadioCommunicationMarker.Only;
                    break;
                case AppModels.RadioCommunicationMarker.Lowest:
                    mappedValue = Contract.RadioCommunicationMarker.Lowest;
                    break;
                case AppModels.RadioCommunicationMarker.Hidden:
                    mappedValue = Contract.RadioCommunicationMarker.Hidden;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(marker));
            }
            return mappedValue;
        }

        internal static Contract.RadioCommunicationFailureReason MapRadioCommunicationFailureReason(
            AppModels.RadioCommunicationFailureReason failureReason)
        {
            return ContractEnumMapper.MapEnum(failureReason, RadioFailureReasons);
        }

        internal static Contract.DistressPassDirection MapDistressPassDirection(
            AppModels.DistressPassDirection agreedDirection)
        {
            Contract.DistressPassDirection mappedValue;
            switch (agreedDirection)
            {
                case AppModels.DistressPassDirection.None:
                    mappedValue = Contract.DistressPassDirection.None;
                    break;
                case AppModels.DistressPassDirection.Left:
                    mappedValue = Contract.DistressPassDirection.Left;
                    break;
                case AppModels.DistressPassDirection.Right:
                    mappedValue = Contract.DistressPassDirection.Right;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(agreedDirection));
            }
            return mappedValue;
        }

        internal static Contract.DistressSignalPhase MapDistressSignalPhase(AppModels.DistressSignalPhase currentStep)
        {
            Contract.DistressSignalPhase mappedValue;
            switch (currentStep)
            {
                case AppModels.DistressSignalPhase.None:
                    mappedValue = Contract.DistressSignalPhase.None;
                    break;
                case AppModels.DistressSignalPhase.VotingToUse:
                    mappedValue = Contract.DistressSignalPhase.VotingToUse;
                    break;
                case AppModels.DistressSignalPhase.VotingDirection:
                    mappedValue = Contract.DistressSignalPhase.VotingDirection;
                    break;
                case AppModels.DistressSignalPhase.SelectingCard:
                    mappedValue = Contract.DistressSignalPhase.SelectingCard;
                    break;
                case AppModels.DistressSignalPhase.Completed:
                    mappedValue = Contract.DistressSignalPhase.Completed;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(currentStep));
            }
            return mappedValue;
        }
    }
}
