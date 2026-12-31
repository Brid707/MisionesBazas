using System;
using Model.Services;
using NUnit.Framework;
using BlindObjectiveParticipantSnapshotContract = Model.GameServices.BlindObjectiveParticipantSnapshot;
using BlindObjectiveResponseContract = Model.GameServices.BlindObjectiveResponse;
using BlindObjectiveResponseSubmissionContract = Model.GameServices.BlindObjectiveResponseSubmission;
using HeartNineIdentificationSubmissionContract = Model.GameServices.HeartNineIdentificationSubmission;
using MissionObjectiveSnapshotContract = Model.GameServices.MissionObjectiveSnapshot;
using MissionObjectiveStatusContract = Model.GameServices.MissionObjectiveStatus;
using MissionObjectiveTokenContract = Model.GameServices.MissionObjectiveToken;
using MissionPreparationConfirmationContract = Model.GameServices.MissionPreparationConfirmation;
using MissionPreparationStageContract = Model.GameServices.MissionPreparationStage;
using MissionRoleAssignmentSubmissionContract = Model.GameServices.MissionRoleAssignmentSubmission;
using MissionTrickDistributionSubmissionContract = Model.GameServices.MissionTrickDistributionSubmission;
using PlayerMissionPreparationSnapshotContract = Model.GameServices.PlayerMissionPreparationSnapshot;

namespace Client.Model.Tests.Match
{
    [TestFixture]
    public sealed class TestsMissionPreparationContractMapper
    {
        private const int UnknownValue = int.MaxValue;
        private const int MissionAttemptId = 101;
        private const int MissionNumber = 102;
        private const int CurrentObjectiveDraftPlayerUserId = 103;
        private const int SingleTrickWinnerParticipantUserId = 107;
        private const int FirstAndLastTrickWinnerParticipantUserId = 108;
        private const int FirstFourTricksWinnerParticipantUserId = 109;
        private const int LastTrickWinnerParticipantUserId = 110;
        private const int HeartNineOwnerParticipantUserId = 111;
        private const int RequiredHeartCaptureParticipantUserId = 112;
        private const string LobbyCode = "ABC123";
        private const long ExpectedMatchStateVersion = 116;
        private const int SelectedParticipantUserId = 117;
        private const int CardId = 119;
        private const int AssignedPlayerUserId = 120;
        private const int CompletedAtTrickNumber = 121;
        private const int ParticipantUserId = 122;

        private static readonly Guid AvailableObjectiveDraftSubmissionId =
            new Guid("5f1c4f0e-6f0b-4a53-9f0e-000000000004");
        private static readonly Guid MissionPreparationStageId = new Guid("5f1c4f0e-6f0b-4a53-9f0e-000000000005");
        private static readonly int[] EligibleRoleParticipantUserIds = { 60, 61 };
        private static readonly Guid MatchId = new Guid("5f1c4f0e-6f0b-4a53-9f0e-000000000014");
        private static readonly Guid MissionPreparationSubmissionId = new Guid("5f1c4f0e-6f0b-4a53-9f0e-000000000015");
        private static readonly Guid MissionObjectiveId = new Guid("5f1c4f0e-6f0b-4a53-9f0e-000000000018");

        [Test]
        public void MapPreparation_MissingPreparation_ReturnsNull()
        {
            PlayerMissionPreparationSnapshot preparation = MissionPreparationContractMapper.MapPreparation(null);

            Assert.That(preparation, Is.Null);
        }

        [TestCase(true, false, false)]
        [TestCase(false, true, false)]
        [TestCase(false, false, true)]
        public void MapPreparation_ActiveAttempt_PreservesData(bool isPreparationComplete,
            bool canRespondToBlindObjectives, bool canIdentifyHeartNineOwnership)
        {
            var contract = new PlayerMissionPreparationSnapshotContract
            {
                MissionAttemptId = MissionAttemptId,
                MissionNumber = MissionNumber,
                IsPreparationComplete = isPreparationComplete,
                CurrentObjectiveDraftPlayerUserId = CurrentObjectiveDraftPlayerUserId,
                AvailableObjectiveDraftSubmissionId = AvailableObjectiveDraftSubmissionId,
                Stage = MissionPreparationStageContract.RoleSelection,
                MissionPreparationStageId = MissionPreparationStageId,
                EligibleRoleParticipantUserIds = EligibleRoleParticipantUserIds,
                CanRespondToBlindObjectives = canRespondToBlindObjectives,
                SingleTrickWinnerParticipantUserId = SingleTrickWinnerParticipantUserId,
                FirstAndLastTrickWinnerParticipantUserId = FirstAndLastTrickWinnerParticipantUserId,
                FirstFourTricksWinnerParticipantUserId = FirstFourTricksWinnerParticipantUserId,
                LastTrickWinnerParticipantUserId = LastTrickWinnerParticipantUserId,
                HeartNineOwnerParticipantUserId = HeartNineOwnerParticipantUserId,
                RequiredHeartCaptureParticipantUserId = RequiredHeartCaptureParticipantUserId,
                CanIdentifyHeartNineOwnership = canIdentifyHeartNineOwnership
            };

            PlayerMissionPreparationSnapshot preparation = MissionPreparationContractMapper.MapPreparation(contract);

            Assert.That(new object[] { preparation.MissionAttemptId, preparation.MissionNumber,
                preparation.IsPreparationComplete, preparation.CurrentObjectiveDraftPlayerUserId,
                preparation.AvailableObjectiveDraftSubmissionId, preparation.Stage,
                preparation.MissionPreparationStageId, preparation.EligibleRoleParticipantUserIds,
                preparation.CanRespondToBlindObjectives, preparation.SingleTrickWinnerParticipantUserId,
                preparation.FirstAndLastTrickWinnerParticipantUserId,
                preparation.FirstFourTricksWinnerParticipantUserId, preparation.LastTrickWinnerParticipantUserId,
                preparation.HeartNineOwnerParticipantUserId, preparation.RequiredHeartCaptureParticipantUserId,
                preparation.CanIdentifyHeartNineOwnership }, Is.EqualTo(new object[] { MissionAttemptId, MissionNumber,
                isPreparationComplete, CurrentObjectiveDraftPlayerUserId, AvailableObjectiveDraftSubmissionId,
                MissionPreparationStage.RoleSelection, MissionPreparationStageId, EligibleRoleParticipantUserIds,
                canRespondToBlindObjectives, SingleTrickWinnerParticipantUserId,
                FirstAndLastTrickWinnerParticipantUserId, FirstFourTricksWinnerParticipantUserId,
                LastTrickWinnerParticipantUserId, HeartNineOwnerParticipantUserId,
                RequiredHeartCaptureParticipantUserId, canIdentifyHeartNineOwnership }));
        }

        [Test]
        public void MapToContract_HeartNineIdentification_PreservesData()
        {
            var submission = new HeartNineIdentificationSubmission
            {
                LobbyCode = LobbyCode,
                MatchId = MatchId,
                MissionAttemptId = MissionAttemptId,
                MissionPreparationStageId = MissionPreparationStageId,
                MissionPreparationSubmissionId = MissionPreparationSubmissionId,
                ExpectedMatchStateVersion = ExpectedMatchStateVersion
            };

            HeartNineIdentificationSubmissionContract contract =
                MissionPreparationContractMapper.MapToContract(submission);

            Assert.That(new object[] { contract.LobbyCode, contract.MatchId, contract.MissionAttemptId,
                contract.MissionPreparationStageId, contract.MissionPreparationSubmissionId,
                contract.ExpectedMatchStateVersion }, Is.EqualTo(new object[] { LobbyCode, MatchId, MissionAttemptId,
                MissionPreparationStageId, MissionPreparationSubmissionId, ExpectedMatchStateVersion }));
        }

        [Test]
        public void MapToContract_MissionTrickDistribution_PreservesData()
        {
            var submission = new MissionTrickDistributionSubmission
            {
                LobbyCode = LobbyCode,
                MatchId = MatchId,
                MissionAttemptId = MissionAttemptId,
                MissionPreparationStageId = MissionPreparationStageId,
                MissionPreparationSubmissionId = MissionPreparationSubmissionId,
                ExpectedMatchStateVersion = ExpectedMatchStateVersion,
                FirstFourTricksWinnerParticipantUserId = FirstFourTricksWinnerParticipantUserId,
                LastTrickWinnerParticipantUserId = LastTrickWinnerParticipantUserId
            };

            MissionTrickDistributionSubmissionContract contract =
                MissionPreparationContractMapper.MapToContract(submission);

            Assert.That(new object[] { contract.LobbyCode, contract.MatchId, contract.MissionAttemptId,
                contract.MissionPreparationStageId, contract.MissionPreparationSubmissionId,
                contract.ExpectedMatchStateVersion, contract.FirstFourTricksWinnerParticipantUserId,
                contract.LastTrickWinnerParticipantUserId }, Is.EqualTo(new object[] { LobbyCode, MatchId,
                MissionAttemptId, MissionPreparationStageId, MissionPreparationSubmissionId, ExpectedMatchStateVersion,
                FirstFourTricksWinnerParticipantUserId, LastTrickWinnerParticipantUserId }));
        }

        [Test]
        public void MapToContract_MissionRoleAssignment_PreservesData()
        {
            var submission = new MissionRoleAssignmentSubmission
            {
                LobbyCode = LobbyCode,
                MatchId = MatchId,
                MissionAttemptId = MissionAttemptId,
                MissionPreparationStageId = MissionPreparationStageId,
                MissionPreparationSubmissionId = MissionPreparationSubmissionId,
                ExpectedMatchStateVersion = ExpectedMatchStateVersion,
                SelectedParticipantUserId = SelectedParticipantUserId
            };

            MissionRoleAssignmentSubmissionContract contract =
                MissionPreparationContractMapper.MapToContract(submission);

            Assert.That(new object[] { contract.LobbyCode, contract.MatchId, contract.MissionAttemptId,
                contract.MissionPreparationStageId, contract.MissionPreparationSubmissionId,
                contract.ExpectedMatchStateVersion, contract.SelectedParticipantUserId }, Is.EqualTo(new object[] {
                LobbyCode, MatchId, MissionAttemptId, MissionPreparationStageId, MissionPreparationSubmissionId,
                ExpectedMatchStateVersion, SelectedParticipantUserId }));
        }

        [Test]
        public void MapToContract_BlindObjectiveResponse_PreservesData()
        {
            var submission = new BlindObjectiveResponseSubmission
            {
                LobbyCode = LobbyCode,
                MatchId = MatchId,
                MissionAttemptId = MissionAttemptId,
                MissionPreparationStageId = MissionPreparationStageId,
                MissionPreparationSubmissionId = MissionPreparationSubmissionId,
                ExpectedMatchStateVersion = ExpectedMatchStateVersion,
                Response = BlindObjectiveResponse.Yes
            };

            BlindObjectiveResponseSubmissionContract contract =
                MissionPreparationContractMapper.MapToContract(submission);

            Assert.That(new object[] { contract.LobbyCode, contract.MatchId, contract.MissionAttemptId,
                contract.MissionPreparationStageId, contract.MissionPreparationSubmissionId,
                contract.ExpectedMatchStateVersion, contract.Response }, Is.EqualTo(new object[] { LobbyCode, MatchId,
                MissionAttemptId, MissionPreparationStageId, MissionPreparationSubmissionId, ExpectedMatchStateVersion,
                BlindObjectiveResponseContract.Yes }));
        }

        [Test]
        public void MapConfirmation_MissingConfirmation_ReturnsNull()
        {
            MissionPreparationConfirmation confirmation = MissionPreparationContractMapper.MapConfirmation(null);

            Assert.That(confirmation, Is.Null);
        }

        [Test]
        public void MapConfirmation_ProcessedRequest_PreservesSubmission()
        {
            var contract = new MissionPreparationConfirmationContract
            {
                MissionPreparationSubmissionId = MissionPreparationSubmissionId
            };

            MissionPreparationConfirmation confirmation = MissionPreparationContractMapper.MapConfirmation(contract);

            Assert.That(confirmation.MissionPreparationSubmissionId, Is.EqualTo(MissionPreparationSubmissionId));
        }

        [Test]
        public void MapPreparation_ObjectivesWithMissingEntry_KeepsOnlyObjectives()
        {
            var objective = new MissionObjectiveSnapshotContract
            {
                MissionObjectiveId = MissionObjectiveId,
                CardId = CardId,
                Token = MissionObjectiveTokenContract.OrderOne,
                AssignedPlayerUserId = AssignedPlayerUserId,
                Status = MissionObjectiveStatusContract.Completed,
                CompletedAtTrickNumber = CompletedAtTrickNumber
            };
            var contract = new PlayerMissionPreparationSnapshotContract { Objectives = new[] { null, objective } };

            PlayerMissionPreparationSnapshot preparation = MissionPreparationContractMapper.MapPreparation(contract);

            Assert.That(preparation.Objectives, Has.One.Matches<MissionObjectiveSnapshot>(IsExpectedObjective));
        }

        [Test]
        public void MapPreparation_ResponsesWithMissingEntry_KeepsOnlyResponses()
        {
            var response = new BlindObjectiveParticipantSnapshotContract
            {
                ParticipantUserId = ParticipantUserId,
                Response = BlindObjectiveResponseContract.Yes
            };
            var contract = new PlayerMissionPreparationSnapshotContract
            {
                BlindObjectiveResponses = new[] { null, response }
            };

            PlayerMissionPreparationSnapshot preparation = MissionPreparationContractMapper.MapPreparation(contract);

            Assert.That(preparation.BlindObjectiveResponses,
                Has.One.Matches<BlindObjectiveParticipantSnapshot>(IsExpectedResponse));
        }

        [Test]
        public void MapPreparation_UnknownStage_ReportsNoStage()
        {
            var contract = new PlayerMissionPreparationSnapshotContract
            {
                Stage = (MissionPreparationStageContract)UnknownValue
            };

            PlayerMissionPreparationSnapshot preparation = MissionPreparationContractMapper.MapPreparation(contract);

            Assert.That(preparation.Stage, Is.EqualTo(MissionPreparationStage.None));
        }

        [Test]
        public void MapPreparation_UnknownObjectiveValues_ReportsPendingObjective()
        {
            var objective = new MissionObjectiveSnapshotContract
            {
                Token = (MissionObjectiveTokenContract)UnknownValue,
                Status = (MissionObjectiveStatusContract)UnknownValue
            };
            var contract = new PlayerMissionPreparationSnapshotContract { Objectives = new[] { objective } };

            MissionObjectiveSnapshot mappedObjective =
                MissionPreparationContractMapper.MapPreparation(contract).Objectives[0];

            Assert.That(new object[] { mappedObjective.Token, mappedObjective.Status },
                Is.EqualTo(new object[] { MissionObjectiveToken.None, MissionObjectiveStatus.Pending }));
        }

        [Test]
        public void MapToContract_UnknownResponse_SendsPendingResponse()
        {
            var submission = new BlindObjectiveResponseSubmission { Response = (BlindObjectiveResponse)UnknownValue };

            BlindObjectiveResponseSubmissionContract contract =
                MissionPreparationContractMapper.MapToContract(submission);

            Assert.That(contract.Response, Is.EqualTo(BlindObjectiveResponseContract.Pending));
        }

        [Test]
        public void MapPreparation_UnknownResponse_ReportsPendingResponse()
        {
            var response = new BlindObjectiveParticipantSnapshotContract
            {
                Response = (BlindObjectiveResponseContract)UnknownValue
            };
            var contract = new PlayerMissionPreparationSnapshotContract
            {
                BlindObjectiveResponses = new[] { response }
            };

            PlayerMissionPreparationSnapshot preparation = MissionPreparationContractMapper.MapPreparation(contract);

            Assert.That(preparation.BlindObjectiveResponses[0].Response, Is.EqualTo(BlindObjectiveResponse.Pending));
        }

        private static bool IsExpectedObjective(MissionObjectiveSnapshot objective)
        {
            return objective.MissionObjectiveId == MissionObjectiveId && objective.CardId == CardId &&
                objective.Token == MissionObjectiveToken.OrderOne &&
                objective.AssignedPlayerUserId == AssignedPlayerUserId &&
                objective.Status == MissionObjectiveStatus.Completed &&
                objective.CompletedAtTrickNumber == CompletedAtTrickNumber;
        }

        private static bool IsExpectedResponse(BlindObjectiveParticipantSnapshot response)
        {
            return response.ParticipantUserId == ParticipantUserId && response.Response == BlindObjectiveResponse.Yes;
        }
    }
}
