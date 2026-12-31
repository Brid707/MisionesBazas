using System;
using Model.Services;
using NUnit.Framework;
using CardPlayDecisionContract = Model.GameServices.CardPlayDecision;
using CardPlaySubmissionContract = Model.GameServices.CardPlaySubmission;
using MatchRejectionReasonContract = Model.GameServices.MatchRejectionReason;
using MissionObjectiveDraftActionContract = Model.GameServices.MissionObjectiveDraftAction;
using MissionObjectiveDraftDecisionContract = Model.GameServices.MissionObjectiveDraftDecision;
using MissionObjectiveDraftRejectionReasonContract = Model.GameServices.MissionObjectiveDraftRejectionReason;
using MissionObjectiveDraftSubmissionContract = Model.GameServices.MissionObjectiveDraftSubmission;
using MissionRetryDecisionContract = Model.GameServices.MissionRetryDecision;
using MissionRetryRejectionReasonContract = Model.GameServices.MissionRetryRejectionReason;
using MissionRetrySubmissionContract = Model.GameServices.MissionRetrySubmission;

namespace Client.Model.Tests.Match
{
    [TestFixture]
    public sealed class TestsMatchDecisionContractMapper
    {
        private const int UnknownValue = int.MaxValue;
        private const string LobbyCode = "ABC123";
        private const long ExpectedMatchStateVersion = 105;
        private const int CardId = 106;
        private const int MissionAttemptId = 107;

        private static readonly Guid CardPlaySubmissionId = new Guid("5f1c4f0e-6f0b-4a53-9f0e-000000000001");
        private static readonly Guid ObjectiveDraftSubmissionId = new Guid("5f1c4f0e-6f0b-4a53-9f0e-000000000002");
        private static readonly Guid MatchId = new Guid("5f1c4f0e-6f0b-4a53-9f0e-000000000004");
        private static readonly Guid SelectedMissionObjectiveId = new Guid("5f1c4f0e-6f0b-4a53-9f0e-000000000008");
        private static readonly Guid MissionRetrySubmissionId = new Guid("5f1c4f0e-6f0b-4a53-9f0e-000000000009");

        [Test]
        public void MapCardPlayDecision_MissingDecision_ReturnsNull()
        {
            CardPlayDecision decision = MatchDecisionContractMapper.MapCardPlayDecision(null);

            Assert.That(decision, Is.Null);
        }

        [Test]
        public void MapCardPlayDecision_ProcessedCard_PreservesData()
        {
            var contract = new CardPlayDecisionContract
            {
                CardPlaySubmissionId = CardPlaySubmissionId,
                IsAccepted = true,
                RejectionReason = MatchRejectionReasonContract.ParticipantNotAllowed
            };

            CardPlayDecision decision = MatchDecisionContractMapper.MapCardPlayDecision(contract);

            Assert.That(new object[] { decision.CardPlaySubmissionId, decision.IsAccepted, decision.RejectionReason },
                Is.EqualTo(new object[] { CardPlaySubmissionId, true, MatchRejectionReason.ParticipantNotAllowed }));
        }

        [Test]
        public void MapDraftDecision_MissingDecision_ReturnsNull()
        {
            MissionObjectiveDraftDecision decision = MatchDecisionContractMapper.MapDraftDecision(null);

            Assert.That(decision, Is.Null);
        }

        [TestCase(true, false)]
        [TestCase(false, true)]
        public void MapDraftDecision_ProcessedAction_PreservesData(bool isAccepted, bool hasCompletedSelectionFreeCycle)
        {
            var contract = new MissionObjectiveDraftDecisionContract
            {
                ObjectiveDraftSubmissionId = ObjectiveDraftSubmissionId,
                IsAccepted = isAccepted,
                RejectionReason = MissionObjectiveDraftRejectionReasonContract.MatchUnavailable,
                HasCompletedSelectionFreeCycle = hasCompletedSelectionFreeCycle
            };

            MissionObjectiveDraftDecision decision = MatchDecisionContractMapper.MapDraftDecision(contract);

            Assert.That(new object[] { decision.ObjectiveDraftSubmissionId, decision.IsAccepted,
                decision.RejectionReason, decision.HasCompletedSelectionFreeCycle }, Is.EqualTo(new object[] {
                ObjectiveDraftSubmissionId, isAccepted, MissionObjectiveDraftRejectionReason.MatchUnavailable,
                hasCompletedSelectionFreeCycle }));
        }

        [Test]
        public void MapRetryDecision_MissingDecision_ReturnsNull()
        {
            MissionRetryDecision decision = MatchDecisionContractMapper.MapRetryDecision(null);

            Assert.That(decision, Is.Null);
        }

        [Test]
        public void MapRetryDecision_ProcessedRetry_PreservesData()
        {
            var contract = new MissionRetryDecisionContract
            {
                IsAccepted = true,
                RejectionReason = MissionRetryRejectionReasonContract.MatchUnavailable
            };

            MissionRetryDecision decision = MatchDecisionContractMapper.MapRetryDecision(contract);

            Assert.That(new object[] { decision.IsAccepted, decision.RejectionReason }, Is.EqualTo(new object[] { true,
                MissionRetryRejectionReason.MatchUnavailable }));
        }

        [Test]
        public void MapToContract_CardPlay_PreservesData()
        {
            var submission = new CardPlaySubmission
            {
                LobbyCode = LobbyCode,
                MatchId = MatchId,
                CardPlaySubmissionId = CardPlaySubmissionId,
                ExpectedMatchStateVersion = ExpectedMatchStateVersion,
                CardId = CardId,
                MissionAttemptId = MissionAttemptId
            };

            CardPlaySubmissionContract contract = MatchDecisionContractMapper.MapToContract(submission);

            Assert.That(new object[] { contract.LobbyCode, contract.MatchId, contract.CardPlaySubmissionId,
                contract.ExpectedMatchStateVersion, contract.CardId, contract.MissionAttemptId },
                Is.EqualTo(new object[] { LobbyCode, MatchId, CardPlaySubmissionId, ExpectedMatchStateVersion, CardId,
                MissionAttemptId }));
        }

        [Test]
        public void MapToContract_MissionObjectiveDraft_PreservesData()
        {
            var submission = new MissionObjectiveDraftSubmission
            {
                LobbyCode = LobbyCode,
                MatchId = MatchId,
                MissionAttemptId = MissionAttemptId,
                ObjectiveDraftSubmissionId = ObjectiveDraftSubmissionId,
                ExpectedMatchStateVersion = ExpectedMatchStateVersion,
                ObjectiveDraftAction = MissionObjectiveDraftAction.SelectObjective,
                SelectedMissionObjectiveId = SelectedMissionObjectiveId
            };

            MissionObjectiveDraftSubmissionContract contract = MatchDecisionContractMapper.MapToContract(submission);

            Assert.That(new object[] { contract.LobbyCode, contract.MatchId, contract.MissionAttemptId,
                contract.ObjectiveDraftSubmissionId, contract.ExpectedMatchStateVersion, contract.ObjectiveDraftAction,
                contract.SelectedMissionObjectiveId }, Is.EqualTo(new object[] { LobbyCode, MatchId, MissionAttemptId,
                ObjectiveDraftSubmissionId, ExpectedMatchStateVersion,
                MissionObjectiveDraftActionContract.SelectObjective, SelectedMissionObjectiveId }));
        }

        [Test]
        public void MapToContract_MissionRetry_PreservesData()
        {
            var submission = new MissionRetrySubmission
            {
                LobbyCode = LobbyCode,
                MatchId = MatchId,
                MissionAttemptId = MissionAttemptId,
                MissionRetrySubmissionId = MissionRetrySubmissionId,
                ExpectedMatchStateVersion = ExpectedMatchStateVersion
            };

            MissionRetrySubmissionContract contract = MatchDecisionContractMapper.MapToContract(submission);

            Assert.That(new object[] { contract.LobbyCode, contract.MatchId, contract.MissionAttemptId,
                contract.MissionRetrySubmissionId, contract.ExpectedMatchStateVersion }, Is.EqualTo(new object[] {
                LobbyCode, MatchId, MissionAttemptId, MissionRetrySubmissionId, ExpectedMatchStateVersion }));
        }

        [Test]
        public void MapCardPlayDecision_UnknownReason_ReportsUnavailableMatch()
        {
            var contract = new CardPlayDecisionContract
            {
                RejectionReason = (MatchRejectionReasonContract)UnknownValue
            };

            CardPlayDecision decision = MatchDecisionContractMapper.MapCardPlayDecision(contract);

            Assert.That(decision.RejectionReason, Is.EqualTo(MatchRejectionReason.MatchUnavailable));
        }

        [Test]
        public void MapDraftDecision_UnknownReason_ReportsInvalidSubmission()
        {
            var contract = new MissionObjectiveDraftDecisionContract
            {
                RejectionReason = (MissionObjectiveDraftRejectionReasonContract)UnknownValue
            };

            MissionObjectiveDraftDecision decision = MatchDecisionContractMapper.MapDraftDecision(contract);

            Assert.That(decision.RejectionReason, Is.EqualTo(MissionObjectiveDraftRejectionReason.InvalidSubmission));
        }

        [Test]
        public void MapRetryDecision_UnknownReason_ReportsUnavailableRetry()
        {
            var contract = new MissionRetryDecisionContract
            {
                RejectionReason = (MissionRetryRejectionReasonContract)UnknownValue
            };

            MissionRetryDecision decision = MatchDecisionContractMapper.MapRetryDecision(contract);

            Assert.That(decision.RejectionReason, Is.EqualTo(MissionRetryRejectionReason.RetryUnavailable));
        }

        [Test]
        public void MapToContract_UnknownDraftAction_SendsUnspecifiedAction()
        {
            var submission = new MissionObjectiveDraftSubmission
            {
                ObjectiveDraftAction = (MissionObjectiveDraftAction)UnknownValue
            };

            MissionObjectiveDraftSubmissionContract contract = MatchDecisionContractMapper.MapToContract(submission);

            Assert.That(contract.ObjectiveDraftAction, Is.EqualTo(MissionObjectiveDraftActionContract.Unspecified));
        }
    }
}
