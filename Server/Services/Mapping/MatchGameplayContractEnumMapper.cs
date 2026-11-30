using System;
using AppModels = Application.Models;
using Contract = Services.DataContracts;

namespace Services.Mapping
{
    /// <summary>Maps application gameplay enum values explicitly to their public WCF counterparts.</summary>
    internal static class MatchGameplayContractEnumMapper
    {
        internal static Contract.MatchRejectionReason MapMatchRejectionReason(
            AppModels.MatchRejectionReason rejectionReason)
        {
            Contract.MatchRejectionReason mappedValue;
            switch (rejectionReason)
            {
                case AppModels.MatchRejectionReason.None:
                    mappedValue = Contract.MatchRejectionReason.None;
                    break;
                case AppModels.MatchRejectionReason.MatchUnavailable:
                    mappedValue = Contract.MatchRejectionReason.MatchUnavailable;
                    break;
                case AppModels.MatchRejectionReason.ParticipantNotAllowed:
                    mappedValue = Contract.MatchRejectionReason.ParticipantNotAllowed;
                    break;
                case AppModels.MatchRejectionReason.InvalidSubmission:
                    mappedValue = Contract.MatchRejectionReason.InvalidSubmission;
                    break;
                case AppModels.MatchRejectionReason.SubmissionIdentityReused:
                    mappedValue = Contract.MatchRejectionReason.SubmissionIdentityReused;
                    break;
                case AppModels.MatchRejectionReason.StaleMatchState:
                    mappedValue = Contract.MatchRejectionReason.StaleMatchState;
                    break;
                case AppModels.MatchRejectionReason.NotPlayerTurn:
                    mappedValue = Contract.MatchRejectionReason.NotPlayerTurn;
                    break;
                case AppModels.MatchRejectionReason.CardNotInHand:
                    mappedValue = Contract.MatchRejectionReason.CardNotInHand;
                    break;
                case AppModels.MatchRejectionReason.MustFollowLeadSuit:
                    mappedValue = Contract.MatchRejectionReason.MustFollowLeadSuit;
                    break;
                case AppModels.MatchRejectionReason.DealCompleted:
                    mappedValue = Contract.MatchRejectionReason.DealCompleted;
                    break;
                case AppModels.MatchRejectionReason.SubmissionCapacityReached:
                    mappedValue = Contract.MatchRejectionReason.SubmissionCapacityReached;
                    break;
                case AppModels.MatchRejectionReason.MissionPreparationRequired:
                    mappedValue = Contract.MatchRejectionReason.MissionPreparationRequired;
                    break;
                case AppModels.MatchRejectionReason.MissionAttemptFinished:
                    mappedValue = Contract.MatchRejectionReason.MissionAttemptFinished;
                    break;
                case AppModels.MatchRejectionReason.WrongMissionAttempt:
                    mappedValue = Contract.MatchRejectionReason.WrongMissionAttempt;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(rejectionReason));
            }
            return mappedValue;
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
            Contract.MissionObjectiveToken mappedValue;
            switch (token)
            {
                case AppModels.MissionObjectiveToken.None:
                    mappedValue = Contract.MissionObjectiveToken.None;
                    break;
                case AppModels.MissionObjectiveToken.OrderOne:
                    mappedValue = Contract.MissionObjectiveToken.OrderOne;
                    break;
                case AppModels.MissionObjectiveToken.OrderTwo:
                    mappedValue = Contract.MissionObjectiveToken.OrderTwo;
                    break;
                case AppModels.MissionObjectiveToken.OrderThree:
                    mappedValue = Contract.MissionObjectiveToken.OrderThree;
                    break;
                case AppModels.MissionObjectiveToken.OrderFour:
                    mappedValue = Contract.MissionObjectiveToken.OrderFour;
                    break;
                case AppModels.MissionObjectiveToken.OrderFive:
                    mappedValue = Contract.MissionObjectiveToken.OrderFive;
                    break;
                case AppModels.MissionObjectiveToken.ArrowOne:
                    mappedValue = Contract.MissionObjectiveToken.ArrowOne;
                    break;
                case AppModels.MissionObjectiveToken.ArrowTwo:
                    mappedValue = Contract.MissionObjectiveToken.ArrowTwo;
                    break;
                case AppModels.MissionObjectiveToken.ArrowThree:
                    mappedValue = Contract.MissionObjectiveToken.ArrowThree;
                    break;
                case AppModels.MissionObjectiveToken.ArrowFour:
                    mappedValue = Contract.MissionObjectiveToken.ArrowFour;
                    break;
                case AppModels.MissionObjectiveToken.Omega:
                    mappedValue = Contract.MissionObjectiveToken.Omega;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(token));
            }
            return mappedValue;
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
            Contract.RadioCommunicationFailureReason mappedValue;
            switch (failureReason)
            {
                case AppModels.RadioCommunicationFailureReason.None:
                    mappedValue = Contract.RadioCommunicationFailureReason.None;
                    break;
                case AppModels.RadioCommunicationFailureReason.InvalidSubmission:
                    mappedValue = Contract.RadioCommunicationFailureReason.InvalidSubmission;
                    break;
                case AppModels.RadioCommunicationFailureReason.MatchUnavailable:
                    mappedValue = Contract.RadioCommunicationFailureReason.MatchUnavailable;
                    break;
                case AppModels.RadioCommunicationFailureReason.ParticipantNotAllowed:
                    mappedValue = Contract.RadioCommunicationFailureReason.ParticipantNotAllowed;
                    break;
                case AppModels.RadioCommunicationFailureReason.WrongMissionAttempt:
                    mappedValue = Contract.RadioCommunicationFailureReason.WrongMissionAttempt;
                    break;
                case AppModels.RadioCommunicationFailureReason.SubmissionIdentityReused:
                    mappedValue = Contract.RadioCommunicationFailureReason.SubmissionIdentityReused;
                    break;
                case AppModels.RadioCommunicationFailureReason.StaleMatchState:
                    mappedValue = Contract.RadioCommunicationFailureReason.StaleMatchState;
                    break;
                case AppModels.RadioCommunicationFailureReason.MissionPreparationRequired:
                    mappedValue = Contract.RadioCommunicationFailureReason.MissionPreparationRequired;
                    break;
                case AppModels.RadioCommunicationFailureReason.MissionAttemptFinished:
                    mappedValue = Contract.RadioCommunicationFailureReason.MissionAttemptFinished;
                    break;
                case AppModels.RadioCommunicationFailureReason.CardNotInHand:
                    mappedValue = Contract.RadioCommunicationFailureReason.CardNotInHand;
                    break;
                case AppModels.RadioCommunicationFailureReason.SpecialCardNotAllowed:
                    mappedValue = Contract.RadioCommunicationFailureReason.SpecialCardNotAllowed;
                    break;
                case AppModels.RadioCommunicationFailureReason.AlreadyCommunicatedThisAttempt:
                    mappedValue = Contract.RadioCommunicationFailureReason.AlreadyCommunicatedThisAttempt;
                    break;
                case AppModels.RadioCommunicationFailureReason.CannotCommunicateDuringActiveTrick:
                    mappedValue = Contract.RadioCommunicationFailureReason.CannotCommunicateDuringActiveTrick;
                    break;
                case AppModels.RadioCommunicationFailureReason.InvalidTokenPositionForCard:
                    mappedValue = Contract.RadioCommunicationFailureReason.InvalidTokenPositionForCard;
                    break;
                case AppModels.RadioCommunicationFailureReason.RequestLimitReached:
                    mappedValue = Contract.RadioCommunicationFailureReason.RequestLimitReached;
                    break;
                case AppModels.RadioCommunicationFailureReason.OperationUnavailable:
                    mappedValue = Contract.RadioCommunicationFailureReason.OperationUnavailable;
                    break;
                case AppModels.RadioCommunicationFailureReason.DisruptedUntilTrick:
                    mappedValue = Contract.RadioCommunicationFailureReason.DisruptedUntilTrick;
                    break;
                case AppModels.RadioCommunicationFailureReason.SilencedByCaptain:
                    mappedValue = Contract.RadioCommunicationFailureReason.SilencedByCaptain;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(failureReason));
            }
            return mappedValue;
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
