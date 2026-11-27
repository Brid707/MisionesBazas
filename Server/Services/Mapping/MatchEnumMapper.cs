using System;
using System.Collections.Generic;
using AppModels = Application.Models;
using Contract = Services.DataContracts;

namespace Services.Mapping
{
    /// <summary>Maps pure application match enums into WCF data contract enums via explicit dictionaries.</summary>
    internal static class MatchEnumMapper
    {
        private static readonly IReadOnlyDictionary<AppModels.MatchRejectionReason, Contract.MatchRejectionReason>
            RejectionReasons = new Dictionary<AppModels.MatchRejectionReason, Contract.MatchRejectionReason>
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
                {
                    AppModels.MatchRejectionReason.MustFollowLeadSuit,
                    Contract.MatchRejectionReason.MustFollowLeadSuit
                },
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

        private static readonly IReadOnlyDictionary<AppModels.RadioCommunicationMode, Contract.RadioCommunicationMode>
            RadioModes = new Dictionary<AppModels.RadioCommunicationMode, Contract.RadioCommunicationMode>
            {
                { AppModels.RadioCommunicationMode.Standard, Contract.RadioCommunicationMode.Standard },
                { AppModels.RadioCommunicationMode.Interference, Contract.RadioCommunicationMode.Interference },
                {
                    AppModels.RadioCommunicationMode.DisruptionUntilTrick2,
                    Contract.RadioCommunicationMode.DisruptionUntilTrick2
                },
                {
                    AppModels.RadioCommunicationMode.DisruptionUntilTrick3,
                    Contract.RadioCommunicationMode.DisruptionUntilTrick3
                }
            };

        private static readonly IReadOnlyDictionary<AppModels.MissionPreparationStage, Contract.MissionPreparationStage>
            PreparationStages = new Dictionary<AppModels.MissionPreparationStage, Contract.MissionPreparationStage>
            {
                { AppModels.MissionPreparationStage.None, Contract.MissionPreparationStage.None },
                { AppModels.MissionPreparationStage.RoleSelection, Contract.MissionPreparationStage.RoleSelection },
                { AppModels.MissionPreparationStage.BlindResponses, Contract.MissionPreparationStage.BlindResponses },
                {
                    AppModels.MissionPreparationStage.AssigneeSelection,
                    Contract.MissionPreparationStage.AssigneeSelection
                },
                {
                    AppModels.MissionPreparationStage.ObjectiveDrafting,
                    Contract.MissionPreparationStage.ObjectiveDrafting
                },
                { AppModels.MissionPreparationStage.PlayingTricks, Contract.MissionPreparationStage.PlayingTricks },
                { AppModels.MissionPreparationStage.Finished, Contract.MissionPreparationStage.Finished },
                {
                    AppModels.MissionPreparationStage.HeartNineIdentification,
                    Contract.MissionPreparationStage.HeartNineIdentification
                },
                {
                    AppModels.MissionPreparationStage.TrickDistributionSelection,
                    Contract.MissionPreparationStage.TrickDistributionSelection
                }
            };

        private static readonly IReadOnlyDictionary<AppModels.MissionObjectiveToken, Contract.MissionObjectiveToken>
            ObjectiveTokens = new Dictionary<AppModels.MissionObjectiveToken, Contract.MissionObjectiveToken>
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

        private static readonly IReadOnlyDictionary<AppModels.MissionObjectiveStatus, Contract.MissionObjectiveStatus>
            ObjectiveStatuses = new Dictionary<AppModels.MissionObjectiveStatus, Contract.MissionObjectiveStatus>
            {
                { AppModels.MissionObjectiveStatus.Pending, Contract.MissionObjectiveStatus.Pending },
                { AppModels.MissionObjectiveStatus.Completed, Contract.MissionObjectiveStatus.Completed },
                { AppModels.MissionObjectiveStatus.Failed, Contract.MissionObjectiveStatus.Failed }
            };

        private static readonly IReadOnlyDictionary<AppModels.BlindObjectiveResponse, Contract.BlindObjectiveResponse>
            BlindResponses = new Dictionary<AppModels.BlindObjectiveResponse, Contract.BlindObjectiveResponse>
            {
                { AppModels.BlindObjectiveResponse.Pending, Contract.BlindObjectiveResponse.Pending },
                { AppModels.BlindObjectiveResponse.Yes, Contract.BlindObjectiveResponse.Yes },
                { AppModels.BlindObjectiveResponse.No, Contract.BlindObjectiveResponse.No }
            };

        private static readonly IReadOnlyDictionary<AppModels.MissionAttemptEvaluationStatus,
            Contract.MissionAttemptEvaluationStatus> EvaluationStatuses =
            new Dictionary<AppModels.MissionAttemptEvaluationStatus, Contract.MissionAttemptEvaluationStatus>
            {
                {
                    AppModels.MissionAttemptEvaluationStatus.NotEvaluated,
                    Contract.MissionAttemptEvaluationStatus.NotEvaluated
                },
                {
                    AppModels.MissionAttemptEvaluationStatus.InProgress,
                    Contract.MissionAttemptEvaluationStatus.InProgress
                },
                {
                    AppModels.MissionAttemptEvaluationStatus.Succeeded,
                    Contract.MissionAttemptEvaluationStatus.Succeeded
                },
                { AppModels.MissionAttemptEvaluationStatus.Failed, Contract.MissionAttemptEvaluationStatus.Failed }
            };

        private static readonly IReadOnlyDictionary<AppModels.MissionEvaluationFailureReason,
            Contract.MissionEvaluationFailureReason> EvaluationFailureReasons =
            new Dictionary<AppModels.MissionEvaluationFailureReason, Contract.MissionEvaluationFailureReason>
            {
                {
                    AppModels.MissionEvaluationFailureReason.None,
                    Contract.MissionEvaluationFailureReason.None
                },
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

        private static readonly IReadOnlyDictionary<AppModels.MissionRetryStatus, Contract.MissionRetryStatus>
            RetryStatuses = new Dictionary<AppModels.MissionRetryStatus, Contract.MissionRetryStatus>
            {
                { AppModels.MissionRetryStatus.Inactive, Contract.MissionRetryStatus.Inactive },
                {
                    AppModels.MissionRetryStatus.WaitingForParticipants,
                    Contract.MissionRetryStatus.WaitingForParticipants
                },
                { AppModels.MissionRetryStatus.CountingDown, Contract.MissionRetryStatus.CountingDown },
                { AppModels.MissionRetryStatus.Preparing, Contract.MissionRetryStatus.Preparing },
                { AppModels.MissionRetryStatus.PreparationFailed, Contract.MissionRetryStatus.PreparationFailed },
                { AppModels.MissionRetryStatus.AttemptLimitReached, Contract.MissionRetryStatus.AttemptLimitReached }
            };

        private static readonly IReadOnlyDictionary<AppModels.MissionTransitionStatus, Contract.MissionTransitionStatus>
            TransitionStatuses = new Dictionary<AppModels.MissionTransitionStatus, Contract.MissionTransitionStatus>
            {
                { AppModels.MissionTransitionStatus.Inactive, Contract.MissionTransitionStatus.Inactive },
                {
                    AppModels.MissionTransitionStatus.WaitingForParticipants,
                    Contract.MissionTransitionStatus.WaitingForParticipants
                },
                { AppModels.MissionTransitionStatus.CountingDown, Contract.MissionTransitionStatus.CountingDown },
                { AppModels.MissionTransitionStatus.Preparing, Contract.MissionTransitionStatus.Preparing },
                {
                    AppModels.MissionTransitionStatus.PreparationFailed,
                    Contract.MissionTransitionStatus.PreparationFailed
                },
                {
                    AppModels.MissionTransitionStatus.AttemptLimitReached,
                    Contract.MissionTransitionStatus.AttemptLimitReached
                },
                {
                    AppModels.MissionTransitionStatus.CampaignCompleted,
                    Contract.MissionTransitionStatus.CampaignCompleted
                },
                {
                    AppModels.MissionTransitionStatus.MissionUnavailable,
                    Contract.MissionTransitionStatus.MissionUnavailable
                }
            };

        private static readonly IReadOnlyDictionary<AppModels.MissionTransitionKind, Contract.MissionTransitionKind>
            TransitionKinds = new Dictionary<AppModels.MissionTransitionKind, Contract.MissionTransitionKind>
            {
                { AppModels.MissionTransitionKind.None, Contract.MissionTransitionKind.None },
                {
                    AppModels.MissionTransitionKind.RetryCurrentMission,
                    Contract.MissionTransitionKind.RetryCurrentMission
                },
                {
                    AppModels.MissionTransitionKind.AdvanceToNextMission,
                    Contract.MissionTransitionKind.AdvanceToNextMission
                }
            };

        private static readonly IReadOnlyDictionary<AppModels.RadioCommunicationMarker,
            Contract.RadioCommunicationMarker> RadioMarkers =
            new Dictionary<AppModels.RadioCommunicationMarker, Contract.RadioCommunicationMarker>
            {
                { AppModels.RadioCommunicationMarker.None, Contract.RadioCommunicationMarker.None },
                { AppModels.RadioCommunicationMarker.Highest, Contract.RadioCommunicationMarker.Highest },
                { AppModels.RadioCommunicationMarker.Only, Contract.RadioCommunicationMarker.Only },
                { AppModels.RadioCommunicationMarker.Lowest, Contract.RadioCommunicationMarker.Lowest },
                { AppModels.RadioCommunicationMarker.Hidden, Contract.RadioCommunicationMarker.Hidden }
            };

        private static readonly IReadOnlyDictionary<AppModels.RadioCommunicationFailureReason,
            Contract.RadioCommunicationFailureReason> RadioFailureReasons =
            new Dictionary<AppModels.RadioCommunicationFailureReason, Contract.RadioCommunicationFailureReason>
            {
                {
                    AppModels.RadioCommunicationFailureReason.None,
                    Contract.RadioCommunicationFailureReason.None
                },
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

        private static readonly IReadOnlyDictionary<AppModels.DistressPassDirection, Contract.DistressPassDirection>
            DistressDirections = new Dictionary<AppModels.DistressPassDirection, Contract.DistressPassDirection>
            {
                { AppModels.DistressPassDirection.None, Contract.DistressPassDirection.None },
                { AppModels.DistressPassDirection.Left, Contract.DistressPassDirection.Left },
                { AppModels.DistressPassDirection.Right, Contract.DistressPassDirection.Right }
            };

        private static readonly IReadOnlyDictionary<AppModels.DistressSignalPhase, Contract.DistressSignalPhase>
            DistressPhases = new Dictionary<AppModels.DistressSignalPhase, Contract.DistressSignalPhase>
            {
                { AppModels.DistressSignalPhase.None, Contract.DistressSignalPhase.None },
                { AppModels.DistressSignalPhase.VotingToUse, Contract.DistressSignalPhase.VotingToUse },
                { AppModels.DistressSignalPhase.VotingDirection, Contract.DistressSignalPhase.VotingDirection },
                { AppModels.DistressSignalPhase.SelectingCard, Contract.DistressSignalPhase.SelectingCard },
                { AppModels.DistressSignalPhase.Completed, Contract.DistressSignalPhase.Completed }
            };

        internal static Contract.MatchRejectionReason MapRejectionReason(AppModels.MatchRejectionReason sourceValue)
        {
            return MapEnum(sourceValue, RejectionReasons);
        }

        internal static Contract.RadioCommunicationMode MapRadioMode(AppModels.RadioCommunicationMode sourceValue)
        {
            return MapEnum(sourceValue, RadioModes);
        }

        internal static Contract.MissionPreparationStage MapPreparationStage(
            AppModels.MissionPreparationStage sourceValue)
        {
            return MapEnum(sourceValue, PreparationStages);
        }

        internal static Contract.MissionObjectiveToken MapObjectiveToken(AppModels.MissionObjectiveToken sourceValue)
        {
            return MapEnum(sourceValue, ObjectiveTokens);
        }

        internal static Contract.MissionObjectiveStatus MapObjectiveStatus(
            AppModels.MissionObjectiveStatus sourceValue)
        {
            return MapEnum(sourceValue, ObjectiveStatuses);
        }

        internal static Contract.BlindObjectiveResponse MapBlindResponse(
            AppModels.BlindObjectiveResponse sourceValue)
        {
            return MapEnum(sourceValue, BlindResponses);
        }

        internal static Contract.MissionAttemptEvaluationStatus MapEvaluationStatus(
            AppModels.MissionAttemptEvaluationStatus sourceValue)
        {
            return MapEnum(sourceValue, EvaluationStatuses);
        }

        internal static Contract.MissionEvaluationFailureReason MapEvaluationFailureReason(
            AppModels.MissionEvaluationFailureReason sourceValue)
        {
            return MapEnum(sourceValue, EvaluationFailureReasons);
        }

        internal static Contract.MissionRetryStatus MapRetryStatus(AppModels.MissionRetryStatus sourceValue)
        {
            return MapEnum(sourceValue, RetryStatuses);
        }

        internal static Contract.MissionTransitionStatus MapTransitionStatus(
            AppModels.MissionTransitionStatus sourceValue)
        {
            return MapEnum(sourceValue, TransitionStatuses);
        }

        internal static Contract.MissionTransitionKind MapTransitionKind(AppModels.MissionTransitionKind sourceValue)
        {
            return MapEnum(sourceValue, TransitionKinds);
        }

        internal static Contract.RadioCommunicationMarker MapRadioMarker(
AppModels.RadioCommunicationMarker sourceValue)
        {
            return MapEnum(sourceValue, RadioMarkers);
        }

        internal static Contract.RadioCommunicationFailureReason MapRadioFailureReason(
            AppModels.RadioCommunicationFailureReason sourceValue)
        {
            return MapEnum(sourceValue, RadioFailureReasons);
        }

        internal static Contract.DistressPassDirection MapDistressDirection(
            AppModels.DistressPassDirection sourceValue)
        {
            return MapEnum(sourceValue, DistressDirections);
        }

        internal static Contract.DistressSignalPhase MapDistressPhase(AppModels.DistressSignalPhase sourceValue)
        {
            return MapEnum(sourceValue, DistressPhases);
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
