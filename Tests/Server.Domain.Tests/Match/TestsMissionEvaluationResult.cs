using System.Collections.Generic;
using Domain;
using NUnit.Framework;
using TrickTakingMissions.Rules.Enums;

namespace Server.Domain.Tests.Match
{
    [TestFixture]
    public sealed class TestsMissionEvaluationResult
    {
        private const int FirstObjectiveCardId = 1;
        private const int SecondObjectiveCardId = 2;
        private const int SingleObjectiveCount = 1;
        private const string InProgressMessage = "Attempt remains in progress.";
        private const string UnmappedFailureReason = "Custom unmapped failure reason.";

        [Test]
        public void Success_ValidObjectives_SetsSucceededStatus()
        {
            List<MissionObjective> objectives = CreateObjectives();

            MissionEvaluationResult result = MissionEvaluationResult.CreateSuccess(objectives,
                MissionFailureReasonCatalog.MissionSuccessMessage);

            Assert.That(result.OverallStatus, Is.EqualTo(MissionAttemptStatus.Succeeded));
        }

        [Test]
        public void Success_ValidObjectives_LeavesFailureCodeAsNone()
        {
            List<MissionObjective> objectives = CreateObjectives();

            MissionEvaluationResult result = MissionEvaluationResult.CreateSuccess(objectives,
                MissionFailureReasonCatalog.MissionSuccessMessage);

            Assert.That(result.FailureCode, Is.EqualTo(MissionEvaluationFailureCode.None));
        }

        [Test]
        public void Success_ValidObjectives_PreservesProvidedMessage()
        {
            List<MissionObjective> objectives = CreateObjectives();

            MissionEvaluationResult result = MissionEvaluationResult.CreateSuccess(objectives,
                MissionFailureReasonCatalog.MissionSuccessMessage);

            Assert.That(result.Message, Is.EqualTo(MissionFailureReasonCatalog.MissionSuccessMessage));
        }

        [Test]
        public void Success_SourceListMutatedAfterCreation_PreservesCopiedObjectivesSnapshot()
        {
            List<MissionObjective> objectives = CreateObjectives();

            MissionEvaluationResult result = MissionEvaluationResult.CreateSuccess(objectives);
            objectives.Add(new MissionObjective { CardId = SecondObjectiveCardId });

            Assert.That(result.UpdatedObjectives.Count, Is.EqualTo(SingleObjectiveCount));
        }

        [Test]
        public void InProgress_ValidObjectives_SetsInProgressStatus()
        {
            List<MissionObjective> objectives = CreateObjectives();

            MissionEvaluationResult result = MissionEvaluationResult.CreateInProgress(objectives, InProgressMessage);

            Assert.That(result.OverallStatus, Is.EqualTo(MissionAttemptStatus.InProgress));
        }

        [Test]
        public void InProgress_ValidObjectives_PreservesProvidedMessage()
        {
            List<MissionObjective> objectives = CreateObjectives();

            MissionEvaluationResult result = MissionEvaluationResult.CreateInProgress(objectives, InProgressMessage);

            Assert.That(result.Message, Is.EqualTo(InProgressMessage));
        }

        [Test]
        public void Fail_KnownFailureReason_SetsFailedStatus()
        {
            List<MissionObjective> objectives = CreateObjectives();

            MissionEvaluationResult result = MissionEvaluationResult.Fail(objectives,
                MissionFailureReasonCatalog.ObjectiveCapturedByWrongSeat);

            Assert.That(result.OverallStatus, Is.EqualTo(MissionAttemptStatus.Failed));
        }

        [Test]
        public void Fail_KnownFailureReason_PreservesFailureMessage()
        {
            List<MissionObjective> objectives = CreateObjectives();

            MissionEvaluationResult result = MissionEvaluationResult.Fail(objectives,
                MissionFailureReasonCatalog.ObjectiveCapturedByWrongSeat);

            Assert.That(result.Message, Is.EqualTo(MissionFailureReasonCatalog.ObjectiveCapturedByWrongSeat));
        }

        [TestCase(MissionFailureReasonCatalog.ObjectiveCapturedByWrongSeat,
            MissionEvaluationFailureCode.ObjectiveCapturedByWrongSeat)]
        [TestCase(MissionFailureReasonCatalog.PrecedingOrderTokenNotCompleted,
            MissionEvaluationFailureCode.PrecedingOrderTokenNotCompleted)]
        [TestCase(MissionFailureReasonCatalog.PrecedingArrowTokenNotCompleted,
            MissionEvaluationFailureCode.PrecedingArrowTokenNotCompleted)]
        [TestCase(MissionFailureReasonCatalog.OmegaObjectiveNotCompletedLast,
            MissionEvaluationFailureCode.OmegaObjectiveNotCompletedLast)]
        [TestCase(MissionFailureReasonCatalog.ObjectivesIncompleteAtMissionEnd,
            MissionEvaluationFailureCode.ObjectivesIncompleteAtMissionEnd)]
        [TestCase(MissionFailureReasonCatalog.Mission48OmegaNotInLastTrick,
            MissionEvaluationFailureCode.Mission48OmegaNotInLastTrick)]
        [TestCase(MissionFailureReasonCatalog.Mission48PendingNonOmegaBeforeLastTrick,
            MissionEvaluationFailureCode.Mission48PendingNonOmegaBeforeLastTrick)]
        [TestCase(MissionFailureReasonCatalog.Mission05AllPlayersWonTrick,
            MissionEvaluationFailureCode.AllParticipantsWonAtLeastOneTrick)]
        [TestCase(MissionFailureReasonCatalog.Mission09NoTrickWonWithOne,
            MissionEvaluationFailureCode.NormalOneDidNotWinTrick)]
        [TestCase(MissionFailureReasonCatalog.Mission13SpecialCardLostTrick,
            MissionEvaluationFailureCode.SpecialCardLostTrick)]
        [TestCase(MissionFailureReasonCatalog.Mission16TrickWonWithNine,
            MissionEvaluationFailureCode.NormalNineWonTrick)]
        [TestCase(MissionFailureReasonCatalog.Mission26LessTwoTricksWonWithOne,
            MissionEvaluationFailureCode.InsufficientNormalOneWinningTricks)]
        [TestCase(MissionFailureReasonCatalog.Mission29TrickDifferenceExceeded,
            MissionEvaluationFailureCode.WonTrickDifferenceExceeded)]
        [TestCase(MissionFailureReasonCatalog.Mission33RoleUnassigned,
            MissionEvaluationFailureCode.SingleTrickWinnerUnassigned)]
        [TestCase(MissionFailureReasonCatalog.Mission34CaptainDidNotWinFirstTrick,
            MissionEvaluationFailureCode.CaptainDidNotWinFirstTrick)]
        [TestCase(MissionFailureReasonCatalog.Mission41RoleUnassigned,
            MissionEvaluationFailureCode.FirstAndLastWinnerUnassigned)]
        [TestCase(MissionFailureReasonCatalog.Mission44SpecialOrderViolated,
            MissionEvaluationFailureCode.SpecialCardWinningOrderViolated)]
        [TestCase(MissionFailureReasonCatalog.Mission46HeartNineUnidentified,
            MissionEvaluationFailureCode.HeartNineOwnerUnidentified)]
        [TestCase(MissionFailureReasonCatalog.Mission50RolesUnassigned,
            MissionEvaluationFailureCode.TrickDistributionUnassigned)]
        public void Fail_KnownFailureReason_MapsExpectedFailureCode(string reason,
            MissionEvaluationFailureCode expectedCode)
        {
            List<MissionObjective> objectives = CreateObjectives();

            MissionEvaluationResult result = MissionEvaluationResult.Fail(objectives, reason);

            Assert.That(result.FailureCode, Is.EqualTo(expectedCode));
        }

        [TestCase(UnmappedFailureReason)]
        [TestCase(null)]
        public void Fail_UnknownOrNullFailureReason_FallsBackToSpecialMissionConstraint(string reason)
        {
            List<MissionObjective> objectives = CreateObjectives();

            MissionEvaluationResult result = MissionEvaluationResult.Fail(objectives, reason);

            Assert.That(result.FailureCode, Is.EqualTo(MissionEvaluationFailureCode.SpecialMissionConstraint));
        }

        private static List<MissionObjective> CreateObjectives()
        {
            return new List<MissionObjective>
            {
                new MissionObjective { CardId = FirstObjectiveCardId }
            };
        }
    }
}
