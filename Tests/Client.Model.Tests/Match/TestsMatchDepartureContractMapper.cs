using System;
using Model.Services;
using NUnit.Framework;
using DepartureResolutionConfirmationContract = Model.GameServices.DepartureResolutionConfirmation;
using DepartureResolutionVoteSubmissionContract = Model.GameServices.DepartureResolutionVoteSubmission;
using LeaveMatchConfirmationContract = Model.GameServices.LeaveMatchConfirmation;
using MatchDepartureOutcomeStatusContract = Model.GameServices.MatchDepartureOutcomeStatus;
using MatchDepartureResolutionSnapshotContract = Model.GameServices.MatchDepartureResolutionSnapshot;
using MatchDepartureVoteOptionContract = Model.GameServices.MatchDepartureVoteOption;

namespace Client.Model.Tests.Match
{
    [TestFixture]
    public sealed class TestsMatchDepartureContractMapper
    {
        private const int UnknownValue = int.MaxValue;
        private const int DepartedUserId = 101;
        private const int RemainingParticipantsCount = 102;
        private const string LobbyCode = "ABC123";
        private const int MissionAttemptId = 106;
        private const long ExpectedMatchStateVersion = 107;

        private static readonly int[] VotedUserIds = { 30, 31 };
        private static readonly Guid MatchId = new Guid("5f1c4f0e-6f0b-4a53-9f0e-000000000005");

        [Test]
        public void MapResolution_MissingResolution_ReturnsNull()
        {
            MatchDepartureResolutionSnapshot resolution = MatchDepartureContractMapper.MapResolution(null);

            Assert.That(resolution, Is.Null);
        }

        [Test]
        public void MapResolution_ActiveVote_PreservesData()
        {
            var contract = new MatchDepartureResolutionSnapshotContract
            {
                IsVotingActive = true,
                DepartedUserId = DepartedUserId,
                RemainingParticipantsCount = RemainingParticipantsCount,
                VotedUserIds = VotedUserIds
            };

            MatchDepartureResolutionSnapshot resolution = MatchDepartureContractMapper.MapResolution(contract);

            Assert.That(new object[] { resolution.IsVotingActive, resolution.DepartedUserId,
                resolution.RemainingParticipantsCount, resolution.VotedUserIds }, Is.EqualTo(new object[] { true,
                DepartedUserId, RemainingParticipantsCount, VotedUserIds }));
        }

        [Test]
        public void MapVoteConfirmation_MissingConfirmation_ReturnsNull()
        {
            DepartureResolutionConfirmation confirmation = MatchDepartureContractMapper.MapVoteConfirmation(null);

            Assert.That(confirmation, Is.Null);
        }

        [Test]
        public void MapVoteConfirmation_RegisteredVote_PreservesStatus()
        {
            var contract = new DepartureResolutionConfirmationContract
            {
                ResolutionStatus = MatchDepartureOutcomeStatusContract.VotingResolution
            };

            DepartureResolutionConfirmation confirmation = MatchDepartureContractMapper.MapVoteConfirmation(contract);

            Assert.That(confirmation.ResolutionStatus, Is.EqualTo(MatchDepartureOutcomeStatus.VotingResolution));
        }

        [Test]
        public void MapLeaveConfirmation_MissingConfirmation_ReturnsNull()
        {
            LeaveMatchConfirmation confirmation = MatchDepartureContractMapper.MapLeaveConfirmation(null);

            Assert.That(confirmation, Is.Null);
        }

        [Test]
        public void MapLeaveConfirmation_ProcessedDeparture_ReportsProcessing()
        {
            var contract = new LeaveMatchConfirmationContract { IsProcessed = true };

            LeaveMatchConfirmation confirmation = MatchDepartureContractMapper.MapLeaveConfirmation(contract);

            Assert.That(confirmation.IsProcessed, Is.EqualTo(true));
        }

        [Test]
        public void MapToContract_SelectedVote_PreservesData()
        {
            var submission = new DepartureResolutionVoteSubmission
            {
                LobbyCode = LobbyCode,
                MatchId = MatchId,
                MissionAttemptId = MissionAttemptId,
                ExpectedMatchStateVersion = ExpectedMatchStateVersion,
                SelectedOption = MatchDepartureVoteOption.RestartMissionWithThreePlayers
            };

            DepartureResolutionVoteSubmissionContract contract = MatchDepartureContractMapper.MapToContract(submission);

            Assert.That(new object[] { contract.LobbyCode, contract.MatchId, contract.MissionAttemptId,
                contract.ExpectedMatchStateVersion, contract.SelectedOption }, Is.EqualTo(new object[] { LobbyCode,
                MatchId, MissionAttemptId, ExpectedMatchStateVersion,
                MatchDepartureVoteOptionContract.RestartMissionWithThreePlayers }));
        }

        [Test]
        public void MapVoteConfirmation_UnknownStatus_ReportsNoOutcome()
        {
            var contract = new DepartureResolutionConfirmationContract
            {
                ResolutionStatus = (MatchDepartureOutcomeStatusContract)UnknownValue
            };

            DepartureResolutionConfirmation confirmation = MatchDepartureContractMapper.MapVoteConfirmation(contract);

            Assert.That(confirmation.ResolutionStatus, Is.EqualTo(MatchDepartureOutcomeStatus.None));
        }

        [Test]
        public void MapToContract_UnknownOption_SendsNoSelection()
        {
            var submission = new DepartureResolutionVoteSubmission
            {
                SelectedOption = (MatchDepartureVoteOption)UnknownValue
            };

            DepartureResolutionVoteSubmissionContract contract = MatchDepartureContractMapper.MapToContract(submission);

            Assert.That(contract.SelectedOption, Is.EqualTo(MatchDepartureVoteOptionContract.None));
        }
    }
}
