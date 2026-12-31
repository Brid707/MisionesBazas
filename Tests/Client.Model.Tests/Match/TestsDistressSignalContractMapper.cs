using System;
using Model.Services;
using NUnit.Framework;
using DistressPassDirectionContract = Model.GameServices.DistressPassDirection;
using DistressSignalActionTypeContract = Model.GameServices.DistressSignalActionType;
using DistressSignalConfirmationContract = Model.GameServices.DistressSignalConfirmation;
using DistressSignalPhaseContract = Model.GameServices.DistressSignalPhase;
using DistressSignalSnapshotContract = Model.GameServices.DistressSignalSnapshot;
using DistressSignalSubmissionContract = Model.GameServices.DistressSignalSubmission;

namespace Client.Model.Tests.Match
{
    [TestFixture]
    public sealed class TestsDistressSignalContractMapper
    {
        private const int UnknownValue = int.MaxValue;
        private const int InitiatorUserId = 102;
        private const string LobbyCode = "ABC123";
        private const int MissionAttemptId = 107;
        private const int CardIdToPass = 108;

        private static readonly int[] SubmittedParticipantUserIds = { 10, 11 };
        private static readonly int[] VotedYesUserIds = { 30, 31 };
        private static readonly int[] DirectionVotedUserIds = { 40, 41 };
        private static readonly Guid MatchId = new Guid("5f1c4f0e-6f0b-4a53-9f0e-000000000005");

        [Test]
        public void MapDistressSignal_MissingSignal_ReturnsNull()
        {
            DistressSignalSnapshot distressSignal = DistressSignalContractMapper.MapDistressSignal(null);

            Assert.That(distressSignal, Is.Null);
        }

        [TestCase(true, false, false)]
        [TestCase(false, true, false)]
        [TestCase(false, false, true)]
        public void MapDistressSignal_ActiveSignal_PreservesData(bool hasUsedDistressSignal, bool isInProgress,
            bool hasBeenRejected)
        {
            var contract = new DistressSignalSnapshotContract
            {
                HasUsedDistressSignal = hasUsedDistressSignal,
                IsInProgress = isInProgress,
                AgreedDirection = DistressPassDirectionContract.Left,
                SubmittedParticipantUserIds = SubmittedParticipantUserIds,
                InitiatorUserId = InitiatorUserId,
                HasBeenRejected = hasBeenRejected,
                CurrentStep = DistressSignalPhaseContract.VotingToUse,
                VotedYesUserIds = VotedYesUserIds,
                DirectionVotedUserIds = DirectionVotedUserIds
            };

            DistressSignalSnapshot distressSignal = DistressSignalContractMapper.MapDistressSignal(contract);

            Assert.That(new object[] { distressSignal.HasUsedDistressSignal, distressSignal.IsInProgress,
                distressSignal.AgreedDirection, distressSignal.SubmittedParticipantUserIds,
                distressSignal.InitiatorUserId, distressSignal.HasBeenRejected, distressSignal.CurrentStep,
                distressSignal.VotedYesUserIds, distressSignal.DirectionVotedUserIds }, Is.EqualTo(new object[] {
                hasUsedDistressSignal, isInProgress, DistressPassDirection.Left, SubmittedParticipantUserIds,
                InitiatorUserId, hasBeenRejected, DistressSignalPhase.VotingToUse, VotedYesUserIds,
                DirectionVotedUserIds }));
        }

        [Test]
        public void MapConfirmation_MissingConfirmation_ReturnsNull()
        {
            DistressSignalConfirmation confirmation = DistressSignalContractMapper.MapConfirmation(null);

            Assert.That(confirmation, Is.Null);
        }

        [Test]
        public void MapConfirmation_ExecutedAction_ReportsExecution()
        {
            var contract = new DistressSignalConfirmationContract { IsExecuted = true };

            DistressSignalConfirmation confirmation = DistressSignalContractMapper.MapConfirmation(contract);

            Assert.That(confirmation.IsExecuted, Is.EqualTo(true));
        }

        [Test]
        public void MapToContract_SelectedAction_PreservesData()
        {
            var submission = new DistressSignalSubmission
            {
                MatchId = MatchId,
                LobbyCode = LobbyCode,
                MissionAttemptId = MissionAttemptId,
                CardIdToPass = CardIdToPass,
                SelectedDirection = DistressPassDirection.Left,
                IsVoteAccepted = true,
                ActionType = DistressSignalActionType.ProposeUsage
            };

            DistressSignalSubmissionContract contract = DistressSignalContractMapper.MapToContract(submission);

            Assert.That(new object[] { contract.MatchId, contract.LobbyCode, contract.MissionAttemptId,
                contract.CardIdToPass, contract.SelectedDirection, contract.IsVoteAccepted, contract.ActionType },
                Is.EqualTo(new object[] { MatchId, LobbyCode, MissionAttemptId, CardIdToPass,
                DistressPassDirectionContract.Left, true, DistressSignalActionTypeContract.ProposeUsage }));
        }

        [Test]
        public void MapDistressSignal_UnknownValues_OffersNoAction()
        {
            var contract = new DistressSignalSnapshotContract
            {
                AgreedDirection = (DistressPassDirectionContract)UnknownValue,
                CurrentStep = (DistressSignalPhaseContract)UnknownValue
            };

            DistressSignalSnapshot distressSignal = DistressSignalContractMapper.MapDistressSignal(contract);

            Assert.That(new object[] { distressSignal.AgreedDirection, distressSignal.CurrentStep },
                Is.EqualTo(new object[] { DistressPassDirection.None, DistressSignalPhase.Completed }));
        }

        [Test]
        public void MapToContract_UnknownValues_SendsNoSelection()
        {
            var submission = new DistressSignalSubmission
            {
                SelectedDirection = (DistressPassDirection)UnknownValue,
                ActionType = (DistressSignalActionType)UnknownValue
            };

            DistressSignalSubmissionContract contract = DistressSignalContractMapper.MapToContract(submission);

            Assert.That(new object[] { contract.SelectedDirection, contract.ActionType },
                Is.EqualTo(new object[] { DistressPassDirectionContract.None, DistressSignalActionTypeContract.None }));
        }
    }
}
