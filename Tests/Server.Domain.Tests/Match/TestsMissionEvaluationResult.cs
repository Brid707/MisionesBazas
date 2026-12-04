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

            MissionEvaluationResult result = MissionEvaluationResult.Success(objectives,
                MissionFailureReasons.MissionSuccessMessage);

            Assert.That(result.OverallStatus, Is.EqualTo(MissionAttemptStatus.Succeeded));
        }

        [Test]
        public void Success_ValidObjectives_LeavesFailureCodeAsNone()
        {
            List<MissionObjective> objectives = CreateObjectives();

            MissionEvaluationResult result = MissionEvaluationResult.Success(objectives,
                MissionFailureReasons.MissionSuccessMessage);

            Assert.That(result.FailureCode, Is.EqualTo(MissionEvaluationFailureCode.None));
        }

        [Test]
        public void Success_ValidObjectives_PreservesProvidedMessage()
        {
            List<MissionObjective> objectives = CreateObjectives();

            MissionEvaluationResult result = MissionEvaluationResult.Success(objectives,
                MissionFailureReasons.MissionSuccessMessage);

            Assert.That(result.Message, Is.EqualTo(MissionFailureReasons.MissionSuccessMessage));
        }

        [Test]
        public void Success_SourceListMutatedAfterCreation_PreservesCopiedObjectivesSnapshot()
        {
            List<MissionObjective> objectives = CreateObjectives();

            MissionEvaluationResult result = MissionEvaluationResult.Success(objectives);
            objectives.Add(new MissionObjective { CardId = SecondObjectiveCardId });

            Assert.That(result.UpdatedObjectives.Count, Is.EqualTo(SingleObjectiveCount));
        }

        [Test]
        public void InProgress_ValidObjectives_SetsInProgressStatus()
        {
            List<MissionObjective> objectives = CreateObjectives();

            MissionEvaluationResult result = MissionEvaluationResult.InProgress(objectives, InProgressMessage);

            Assert.That(result.OverallStatus, Is.EqualTo(MissionAttemptStatus.InProgress));
        }

        [Test]
        public void InProgress_ValidObjectives_PreservesProvidedMessage()
        {
            List<MissionObjective> objectives = CreateObjectives();

            MissionEvaluationResult result = MissionEvaluationResult.InProgress(objectives, InProgressMessage);

            Assert.That(result.Message, Is.EqualTo(InProgressMessage));
        }

        [Test]
        public void Fail_KnownFailureReason_SetsFailedStatus()
        {
            List<MissionObjective> objectives = CreateObjectives();

            MissionEvaluationResult result = MissionEvaluationResult.Fail(objectives,
                MissionFailureReasons.ObjectiveCapturedByWrongSeat);

            Assert.That(result.OverallStatus, Is.EqualTo(MissionAttemptStatus.Failed));
        }

        [Test]
        public void Fail_KnownFailureReason_PreservesFailureMessage()
        {
            List<MissionObjective> objectives = CreateObjectives();

            MissionEvaluationResult result = MissionEvaluationResult.Fail(objectives,
                MissionFailureReasons.ObjectiveCapturedByWrongSeat);

            Assert.That(result.Message, Is.EqualTo(MissionFailureReasons.ObjectiveCapturedByWrongSeat));
        }

        [TestCase(MissionFailureReasons.ObjectiveCapturedByWrongSeat,
            MissionEvaluationFailureCode.ObjectiveCapturedByWrongSeat)]
        [TestCase(MissionFailureReasons.PrecedingOrderTokenNotCompleted,
            MissionEvaluationFailureCode.PrecedingOrderTokenNotCompleted)]
        [TestCase(MissionFailureReasons.PrecedingArrowTokenNotCompleted,
            MissionEvaluationFailureCode.PrecedingArrowTokenNotCompleted)]
        [TestCase(MissionFailureReasons.OmegaObjectiveNotCompletedLast,
            MissionEvaluationFailureCode.OmegaObjectiveNotCompletedLast)]
        [TestCase(MissionFailureReasons.ObjectivesIncompleteAtMissionEnd,
            MissionEvaluationFailureCode.ObjectivesIncompleteAtMissionEnd)]
        [TestCase(MissionFailureReasons.Mission48OmegaNotInLastTrick,
            MissionEvaluationFailureCode.Mission48OmegaNotInLastTrick)]
        [TestCase(MissionFailureReasons.Mission48PendingNonOmegaBeforeLastTrick,
            MissionEvaluationFailureCode.Mission48PendingNonOmegaBeforeLastTrick)]
        [TestCase(MissionFailureReasons.Mission05AllPlayersWonTrick,
            MissionEvaluationFailureCode.AllParticipantsWonAtLeastOneTrick)]
        [TestCase(MissionFailureReasons.Mission09NoTrickWonWithOne,
            MissionEvaluationFailureCode.NormalOneDidNotWinTrick)]
        [TestCase(MissionFailureReasons.Mission13SpecialCardLostTrick,
            MissionEvaluationFailureCode.SpecialCardLostTrick)]
        [TestCase(MissionFailureReasons.Mission16TrickWonWithNine, MissionEvaluationFailureCode.NormalNineWonTrick)]
        [TestCase(MissionFailureReasons.Mission26LessTwoTricksWonWithOne,
            MissionEvaluationFailureCode.InsufficientNormalOneWinningTricks)]
        [TestCase(MissionFailureReasons.Mission29TrickDifferenceExceeded,
            MissionEvaluationFailureCode.WonTrickDifferenceExceeded)]
        [TestCase(MissionFailureReasons.Mission33RoleUnassigned,
            MissionEvaluationFailureCode.SingleTrickWinnerUnassigned)]
        [TestCase(MissionFailureReasons.Mission34CaptainDidNotWinFirstTrick,
            MissionEvaluationFailureCode.CaptainDidNotWinFirstTrick)]
        [TestCase(MissionFailureReasons.Mission41RoleUnassigned,
            MissionEvaluationFailureCode.FirstAndLastWinnerUnassigned)]
        [TestCase(MissionFailureReasons.Mission44SpecialOrderViolated,
            MissionEvaluationFailureCode.SpecialCardWinningOrderViolated)]
        [TestCase(MissionFailureReasons.Mission46HeartNineUnidentified,
            MissionEvaluationFailureCode.HeartNineOwnerUnidentified)]
        [TestCase(MissionFailureReasons.Mission50RolesUnassigned,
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
