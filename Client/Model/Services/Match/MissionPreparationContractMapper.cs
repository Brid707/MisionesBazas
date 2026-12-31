using System.Collections.Generic;
using System.Linq;
using BlindObjectiveParticipantSnapshotContract = Model.GameServices.BlindObjectiveParticipantSnapshot;
using BlindObjectiveResponseContract = Model.GameServices.BlindObjectiveResponse;
using BlindObjectiveResponseSubmissionContract = Model.GameServices.BlindObjectiveResponseSubmission;
using HeartNineIdentificationSubmissionContract = Model.GameServices.HeartNineIdentificationSubmission;
using MissionObjectiveSnapshotContract = Model.GameServices.MissionObjectiveSnapshot;
using MissionPreparationConfirmationContract = Model.GameServices.MissionPreparationConfirmation;
using MissionRoleAssignmentSubmissionContract = Model.GameServices.MissionRoleAssignmentSubmission;
using MissionTrickDistributionSubmissionContract = Model.GameServices.MissionTrickDistributionSubmission;
using PlayerMissionPreparationSnapshotContract = Model.GameServices.PlayerMissionPreparationSnapshot;

namespace Model.Services
{
    /// <summary>Translates the mission preparation contracts to client models and back.</summary>
    internal static class MissionPreparationContractMapper
    {
        public static PlayerMissionPreparationSnapshot MapPreparation(
            PlayerMissionPreparationSnapshotContract preparation)
        {
            PlayerMissionPreparationSnapshot mappedPreparation = null;
            if (preparation != null)
            {
                mappedPreparation = new PlayerMissionPreparationSnapshot
                {
                    MissionAttemptId = preparation.MissionAttemptId,
                    MissionNumber = preparation.MissionNumber,
                    IsPreparationComplete = preparation.IsPreparationComplete,
                    CurrentObjectiveDraftPlayerUserId = preparation.CurrentObjectiveDraftPlayerUserId,
                    Objectives = MapObjectives(preparation.Objectives),
                    AvailableObjectiveDraftSubmissionId = preparation.AvailableObjectiveDraftSubmissionId,
                    Stage = ContractEnumMapper.Map(preparation.Stage, MissionPreparationStage.None),
                    MissionPreparationStageId = preparation.MissionPreparationStageId,
                    EligibleRoleParticipantUserIds = preparation.EligibleRoleParticipantUserIds,
                    CanRespondToBlindObjectives = preparation.CanRespondToBlindObjectives,
                    BlindObjectiveResponses = MapBlindResponses(preparation.BlindObjectiveResponses),
                    SingleTrickWinnerParticipantUserId = preparation.SingleTrickWinnerParticipantUserId,
                    FirstAndLastTrickWinnerParticipantUserId = preparation.FirstAndLastTrickWinnerParticipantUserId,
                    FirstFourTricksWinnerParticipantUserId = preparation.FirstFourTricksWinnerParticipantUserId,
                    LastTrickWinnerParticipantUserId = preparation.LastTrickWinnerParticipantUserId,
                    HeartNineOwnerParticipantUserId = preparation.HeartNineOwnerParticipantUserId,
                    RequiredHeartCaptureParticipantUserId = preparation.RequiredHeartCaptureParticipantUserId,
                    CanIdentifyHeartNineOwnership = preparation.CanIdentifyHeartNineOwnership
                };
            }
            return mappedPreparation;
        }

        public static MissionPreparationConfirmation MapConfirmation(
            MissionPreparationConfirmationContract confirmation)
        {
            MissionPreparationConfirmation mappedConfirmation = null;
            if (confirmation != null)
            {
                mappedConfirmation = new MissionPreparationConfirmation
                {
                    MissionPreparationSubmissionId = confirmation.MissionPreparationSubmissionId
                };
            }
            return mappedConfirmation;
        }

        public static HeartNineIdentificationSubmissionContract MapToContract(
            HeartNineIdentificationSubmission submission)
        {
            return new HeartNineIdentificationSubmissionContract
            {
                LobbyCode = submission.LobbyCode,
                MatchId = submission.MatchId,
                MissionAttemptId = submission.MissionAttemptId,
                MissionPreparationStageId = submission.MissionPreparationStageId,
                MissionPreparationSubmissionId = submission.MissionPreparationSubmissionId,
                ExpectedMatchStateVersion = submission.ExpectedMatchStateVersion
            };
        }

        public static MissionTrickDistributionSubmissionContract MapToContract(
            MissionTrickDistributionSubmission submission)
        {
            return new MissionTrickDistributionSubmissionContract
            {
                LobbyCode = submission.LobbyCode,
                MatchId = submission.MatchId,
                MissionAttemptId = submission.MissionAttemptId,
                MissionPreparationStageId = submission.MissionPreparationStageId,
                MissionPreparationSubmissionId = submission.MissionPreparationSubmissionId,
                ExpectedMatchStateVersion = submission.ExpectedMatchStateVersion,
                FirstFourTricksWinnerParticipantUserId = submission.FirstFourTricksWinnerParticipantUserId,
                LastTrickWinnerParticipantUserId = submission.LastTrickWinnerParticipantUserId
            };
        }

        public static MissionRoleAssignmentSubmissionContract MapToContract(MissionRoleAssignmentSubmission submission)
        {
            return new MissionRoleAssignmentSubmissionContract
            {
                LobbyCode = submission.LobbyCode,
                MatchId = submission.MatchId,
                MissionAttemptId = submission.MissionAttemptId,
                MissionPreparationStageId = submission.MissionPreparationStageId,
                MissionPreparationSubmissionId = submission.MissionPreparationSubmissionId,
                ExpectedMatchStateVersion = submission.ExpectedMatchStateVersion,
                SelectedParticipantUserId = submission.SelectedParticipantUserId
            };
        }

        public static BlindObjectiveResponseSubmissionContract MapToContract(
            BlindObjectiveResponseSubmission submission)
        {
            return new BlindObjectiveResponseSubmissionContract
            {
                LobbyCode = submission.LobbyCode,
                MatchId = submission.MatchId,
                MissionAttemptId = submission.MissionAttemptId,
                MissionPreparationStageId = submission.MissionPreparationStageId,
                MissionPreparationSubmissionId = submission.MissionPreparationSubmissionId,
                ExpectedMatchStateVersion = submission.ExpectedMatchStateVersion,
                Response = ContractEnumMapper.Map(submission.Response, BlindObjectiveResponseContract.Pending)
            };
        }

        private static MissionObjectiveSnapshot[] MapObjectives(
            IEnumerable<MissionObjectiveSnapshotContract> objectives)
        {
            return objectives?.Where(objective => objective != null).Select(MapObjective).ToArray();
        }

        private static MissionObjectiveSnapshot MapObjective(MissionObjectiveSnapshotContract objective)
        {
            return new MissionObjectiveSnapshot
            {
                MissionObjectiveId = objective.MissionObjectiveId,
                CardId = objective.CardId,
                Token = ContractEnumMapper.Map(objective.Token, MissionObjectiveToken.None),
                AssignedPlayerUserId = objective.AssignedPlayerUserId,
                Status = ContractEnumMapper.Map(objective.Status, MissionObjectiveStatus.Pending),
                CompletedAtTrickNumber = objective.CompletedAtTrickNumber
            };
        }

        private static BlindObjectiveParticipantSnapshot[] MapBlindResponses(
            IEnumerable<BlindObjectiveParticipantSnapshotContract> responses)
        {
            return responses?.Where(response => response != null).Select(MapBlindResponse).ToArray();
        }

        private static BlindObjectiveParticipantSnapshot MapBlindResponse(
            BlindObjectiveParticipantSnapshotContract response)
        {
            return new BlindObjectiveParticipantSnapshot
            {
                ParticipantUserId = response.ParticipantUserId,
                Response = ContractEnumMapper.Map(response.Response, BlindObjectiveResponse.Pending)
            };
        }
    }
}
