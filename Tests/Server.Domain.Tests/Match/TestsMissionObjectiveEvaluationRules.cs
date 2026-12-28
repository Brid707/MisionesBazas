using System.Collections.Generic;
using Domain;
using NUnit.Framework;
using TrickTakingMissions.Rules.Enums;
using TrickTakingMissions.Rules.Models;
using TrickTakingMissions.Rules.Rules;

namespace Server.Domain.Tests.Match
{
    [TestFixture]
    public sealed class TestsMissionObjectiveEvaluationRules
    {
        private const int Mission01 = 1;
        private const int Mission48 = 48;
        private const int ThreePlayers = LobbyRoomRules.MinimumPlayerLimit;
        private const int FirstTrickNumber = 1;
        private const int CompletedTrickNumber = 4;
        private const int TotalTricksThreePlayers = 13;

        private const byte SeatZero = 0;
        private const byte FirstPlayOrder = 0;

        private const int FirstCardId = 1;
        private const int SecondCardId = 2;
        private const int ThirdCardId = 3;
        private const int UnknownCardId = 99;

        private const int ZeroCompleted = 0;
        private const int OneCompleted = 1;
        private const int TwoFinalPosition = 2;
        private const int FirstObjectiveIndex = 0;
        private const int SecondObjectiveIndex = 1;

        [TestCase(ObjectiveTokenType.OrderOne)]
        [TestCase(ObjectiveTokenType.OrderTwo)]
        [TestCase(ObjectiveTokenType.OrderThree)]
        [TestCase(ObjectiveTokenType.OrderFour)]
        [TestCase(ObjectiveTokenType.OrderFive)]
        public void IsNumericObjective_OrderToken_ReturnsTrue(ObjectiveTokenType token)
        {
            MissionObjective objective = CreateObjective(FirstCardId, token);

            bool isNumeric = MissionObjectiveEvaluator.IsNumericObjective(objective);

            Assert.That(isNumeric, Is.True);
        }

        [TestCase(ObjectiveTokenType.None)]
        [TestCase(ObjectiveTokenType.ArrowOne)]
        [TestCase(ObjectiveTokenType.ArrowFour)]
        [TestCase(ObjectiveTokenType.Omega)]
        public void IsNumericObjective_NonOrderToken_ReturnsFalse(ObjectiveTokenType token)
        {
            MissionObjective objective = CreateObjective(FirstCardId, token);

            bool isNumeric = MissionObjectiveEvaluator.IsNumericObjective(objective);

            Assert.That(isNumeric, Is.False);
        }

        [TestCase(ObjectiveTokenType.ArrowOne)]
        [TestCase(ObjectiveTokenType.ArrowTwo)]
        [TestCase(ObjectiveTokenType.ArrowThree)]
        [TestCase(ObjectiveTokenType.ArrowFour)]
        public void IsArrowObjective_ArrowToken_ReturnsTrue(ObjectiveTokenType token)
        {
            MissionObjective objective = CreateObjective(FirstCardId, token);

            bool isArrow = MissionObjectiveEvaluator.IsArrowObjective(objective);

            Assert.That(isArrow, Is.True);
        }

        [TestCase(ObjectiveTokenType.None)]
        [TestCase(ObjectiveTokenType.OrderOne)]
        [TestCase(ObjectiveTokenType.OrderFive)]
        [TestCase(ObjectiveTokenType.Omega)]
        public void IsArrowObjective_NonArrowToken_ReturnsFalse(ObjectiveTokenType token)
        {
            MissionObjective objective = CreateObjective(FirstCardId, token);

            bool isArrow = MissionObjectiveEvaluator.IsArrowObjective(objective);

            Assert.That(isArrow, Is.False);
        }

        [Test]
        public void IsPendingArrowPredecessor_EarlierPendingArrow_ReturnsTrue()
        {
            MissionObjective objective = CreateObjective(FirstCardId, ObjectiveTokenType.ArrowOne);

            bool isPendingPredecessor = MissionObjectiveEvaluator.IsPendingArrowPredecessor(objective,
                ObjectiveTokenType.ArrowTwo);

            Assert.That(isPendingPredecessor, Is.True);
        }

        [Test]
        public void IsPendingArrowPredecessor_EarlierCompletedArrow_ReturnsFalse()
        {
            MissionObjective objective = CreateObjective(FirstCardId, ObjectiveTokenType.ArrowOne,
                ObjectiveStatus.Completed);

            bool isPendingPredecessor = MissionObjectiveEvaluator.IsPendingArrowPredecessor(objective,
                ObjectiveTokenType.ArrowTwo);

            Assert.That(isPendingPredecessor, Is.False);
        }

        [TestCase(ObjectiveTokenType.ArrowTwo)]
        [TestCase(ObjectiveTokenType.ArrowThree)]
        [TestCase(ObjectiveTokenType.OrderOne)]
        public void IsPendingArrowPredecessor_SameLaterOrNonArrowToken_ReturnsFalse(ObjectiveTokenType token)
        {
            MissionObjective objective = CreateObjective(FirstCardId, token);

            bool isPendingPredecessor = MissionObjectiveEvaluator.IsPendingArrowPredecessor(objective,
                ObjectiveTokenType.ArrowTwo);

            Assert.That(isPendingPredecessor, Is.False);
        }

        [Test]
        public void IsDisplacedNumericObjective_PendingNumericInsideCompletionWindow_ReturnsTrue()
        {
            MissionObjective objective = CreateObjective(FirstCardId, ObjectiveTokenType.OrderTwo);

            bool isDisplaced = MissionObjectiveEvaluator.IsDisplacedNumericObjective(objective, ZeroCompleted,
                TwoFinalPosition);

            Assert.That(isDisplaced, Is.True);
        }

        [Test]
        public void IsDisplacedNumericObjective_CompletedNumericInsideWindow_ReturnsFalse()
        {
            MissionObjective objective = CreateObjective(FirstCardId, ObjectiveTokenType.OrderTwo,
                ObjectiveStatus.Completed);

            bool isDisplaced = MissionObjectiveEvaluator.IsDisplacedNumericObjective(objective, ZeroCompleted,
                TwoFinalPosition);

            Assert.That(isDisplaced, Is.False);
        }

        [Test]
        public void IsDisplacedNumericObjective_PendingNumericOutsideWindow_ReturnsFalse()
        {
            MissionObjective objective = CreateObjective(FirstCardId, ObjectiveTokenType.OrderThree);

            bool isDisplaced = MissionObjectiveEvaluator.IsDisplacedNumericObjective(objective, ZeroCompleted,
                TwoFinalPosition);

            Assert.That(isDisplaced, Is.False);
        }

        [Test]
        public void ValidateSimultaneousCaptureConflicts_PlainAndSingleArrowCaptured_ReturnsNull()
        {
            MissionObjective plainObjective = CreateObjective(FirstCardId, ObjectiveTokenType.None);
            MissionObjective arrowObjective = CreateObjective(SecondCardId, ObjectiveTokenType.ArrowOne);
            List<MissionObjective> updatedObjectives = new List<MissionObjective> { plainObjective, arrowObjective };

            MissionEvaluationResult result = MissionObjectiveEvaluator.ValidateSimultaneousCaptureConflicts(
                updatedObjectives, updatedObjectives);

            Assert.That(result, Is.Null);
        }

        [Test]
        public void ValidateSimultaneousCaptureConflicts_NumericAndPlainCaptured_ReturnsMultipleOrderedFailure()
        {
            MissionObjective numericObjective = CreateObjective(FirstCardId, ObjectiveTokenType.OrderOne);
            MissionObjective plainObjective = CreateObjective(SecondCardId, ObjectiveTokenType.None);
            List<MissionObjective> updatedObjectives = new List<MissionObjective> { numericObjective, plainObjective };

            MissionEvaluationResult result = MissionObjectiveEvaluator.ValidateSimultaneousCaptureConflicts(
                updatedObjectives, updatedObjectives);

            Assert.That(result.FailureCode, Is.EqualTo(MissionEvaluationFailureCode.MultipleOrderedTokensInSameTrick));
        }

        [Test]
        public void ValidateSimultaneousCaptureConflicts_TwoArrowsCaptured_ReturnsMultipleArrowFailure()
        {
            MissionObjective firstArrow = CreateObjective(FirstCardId, ObjectiveTokenType.ArrowOne);
            MissionObjective secondArrow = CreateObjective(SecondCardId, ObjectiveTokenType.ArrowTwo);
            List<MissionObjective> updatedObjectives = new List<MissionObjective> { firstArrow, secondArrow };

            MissionEvaluationResult result = MissionObjectiveEvaluator.ValidateSimultaneousCaptureConflicts(
                updatedObjectives, updatedObjectives);

            Assert.That(result.FailureCode, Is.EqualTo(MissionEvaluationFailureCode.MultipleArrowTokensInSameTrick));
        }

        [Test]
        public void ValidateSimultaneousCaptureConflicts_OmegaAndPlainCaptured_ReturnsOmegaSimultaneousFailure()
        {
            MissionObjective omegaObjective = CreateObjective(FirstCardId, ObjectiveTokenType.Omega);
            MissionObjective plainObjective = CreateObjective(SecondCardId, ObjectiveTokenType.None);
            List<MissionObjective> updatedObjectives = new List<MissionObjective> { omegaObjective, plainObjective };

            MissionEvaluationResult result = MissionObjectiveEvaluator.ValidateSimultaneousCaptureConflicts(
                updatedObjectives, updatedObjectives);

            Assert.That(result.FailureCode, Is.EqualTo(MissionEvaluationFailureCode.OmegaSimultaneousCompletion));
        }

        [Test]
        public void ValidateNumericTokenPosition_OrderOneAsFirstCompletion_ReturnsNull()
        {
            MissionObjective orderOne = CreateObjective(FirstCardId, ObjectiveTokenType.OrderOne);
            List<MissionObjective> updatedObjectives = new List<MissionObjective> { orderOne };

            MissionEvaluationResult result = MissionObjectiveEvaluator.ValidateNumericTokenPosition(orderOne,
                ZeroCompleted, updatedObjectives);

            Assert.That(result, Is.Null);
        }

        [Test]
        public void ValidateNumericTokenPosition_OrderTwoBeforeOrderOne_ReturnsPrecedingOrderFailure()
        {
            MissionObjective orderTwo = CreateObjective(FirstCardId, ObjectiveTokenType.OrderTwo);
            List<MissionObjective> updatedObjectives = new List<MissionObjective> { orderTwo };

            MissionEvaluationResult result = MissionObjectiveEvaluator.ValidateNumericTokenPosition(orderTwo,
                ZeroCompleted, updatedObjectives);

            Assert.That(result.FailureCode, Is.EqualTo(MissionEvaluationFailureCode.PrecedingOrderTokenNotCompleted));
        }

        [Test]
        public void ValidateNumericTokenPosition_PlainObjectiveTakesReservedOrderOneSlot_MarksOrderOneFailed()
        {
            MissionObjective orderOne = CreateObjective(FirstCardId, ObjectiveTokenType.OrderOne);
            MissionObjective plainObjective = CreateObjective(SecondCardId, ObjectiveTokenType.None);
            List<MissionObjective> updatedObjectives = new List<MissionObjective> { orderOne, plainObjective };

            MissionEvaluationResult result = MissionObjectiveEvaluator.ValidateNumericTokenPosition(plainObjective,
                ZeroCompleted, updatedObjectives);

            Assert.That(result.UpdatedObjectives[FirstObjectiveIndex].Status, Is.EqualTo(ObjectiveStatus.Failed));
        }

        [Test]
        public void ValidateReservedNumericPositions_TwoPlainObjectivesDisplaceOrderTwo_ReturnsPrecedingOrderFailure()
        {
            MissionObjective firstPlain = CreateObjective(FirstCardId, ObjectiveTokenType.None);
            MissionObjective secondPlain = CreateObjective(SecondCardId, ObjectiveTokenType.None);
            MissionObjective orderTwo = CreateObjective(ThirdCardId, ObjectiveTokenType.OrderTwo);
            List<MissionObjective> updatedObjectives = new List<MissionObjective> { firstPlain, secondPlain, orderTwo };
            MissionObjective[] capturedObjectives = { firstPlain, secondPlain };

            MissionEvaluationResult result = MissionObjectiveEvaluator.ValidateReservedNumericPositions(
                capturedObjectives, updatedObjectives, ZeroCompleted);

            Assert.That(result.FailureCode, Is.EqualTo(MissionEvaluationFailureCode.PrecedingOrderTokenNotCompleted));
        }

        [Test]
        public void ValidateRelativeToken_ArrowTwoWithPendingArrowOne_ReturnsPrecedingArrowFailure()
        {
            MissionObjective arrowOne = CreateObjective(FirstCardId, ObjectiveTokenType.ArrowOne);
            MissionObjective arrowTwo = CreateObjective(SecondCardId, ObjectiveTokenType.ArrowTwo);
            List<MissionObjective> updatedObjectives = new List<MissionObjective> { arrowOne, arrowTwo };
            MissionEvaluationContext context = CreateContext(Mission01, FirstTrickNumber, updatedObjectives);

            MissionEvaluationResult result = MissionObjectiveEvaluator.ValidateRelativeToken(context, arrowTwo,
                updatedObjectives);

            Assert.That(result.FailureCode, Is.EqualTo(MissionEvaluationFailureCode.PrecedingArrowTokenNotCompleted));
        }

        [Test]
        public void ValidateRelativeToken_ArrowTwoAfterCompletedArrowOne_ReturnsNull()
        {
            MissionObjective arrowOne = CreateObjective(FirstCardId, ObjectiveTokenType.ArrowOne,
                ObjectiveStatus.Completed);
            MissionObjective arrowTwo = CreateObjective(SecondCardId, ObjectiveTokenType.ArrowTwo);
            List<MissionObjective> updatedObjectives = new List<MissionObjective> { arrowOne, arrowTwo };
            MissionEvaluationContext context = CreateContext(Mission01, FirstTrickNumber, updatedObjectives);

            MissionEvaluationResult result = MissionObjectiveEvaluator.ValidateRelativeToken(context, arrowTwo,
                updatedObjectives);

            Assert.That(result, Is.Null);
        }

        [Test]
        public void ValidateOmegaPrecedence_OtherObjectiveStillPending_ReturnsOmegaNotLastFailure()
        {
            MissionObjective pendingObjective = CreateObjective(FirstCardId, ObjectiveTokenType.None);
            MissionObjective omegaObjective = CreateObjective(SecondCardId, ObjectiveTokenType.Omega);
            List<MissionObjective> updatedObjectives = new List<MissionObjective> { pendingObjective, omegaObjective };
            MissionEvaluationContext context = CreateContext(Mission01, FirstTrickNumber, updatedObjectives);

            MissionEvaluationResult result = MissionObjectiveEvaluator.ValidateOmegaPrecedence(context, omegaObjective,
                updatedObjectives);

            Assert.That(result.FailureCode, Is.EqualTo(MissionEvaluationFailureCode.OmegaObjectiveNotCompletedLast));
        }

        [Test]
        public void ValidateOmegaPrecedence_AllOtherObjectivesCompletedStandardMission_ReturnsNull()
        {
            MissionObjective completedObjective = CreateObjective(FirstCardId, ObjectiveTokenType.None,
                ObjectiveStatus.Completed);
            MissionObjective omegaObjective = CreateObjective(SecondCardId, ObjectiveTokenType.Omega);
            List<MissionObjective> updatedObjectives = new List<MissionObjective> { completedObjective,
                omegaObjective };
            MissionEvaluationContext context = CreateContext(Mission01, FirstTrickNumber, updatedObjectives);

            MissionEvaluationResult result = MissionObjectiveEvaluator.ValidateOmegaPrecedence(context, omegaObjective,
                updatedObjectives);

            Assert.That(result, Is.Null);
        }

        [Test]
        public void ValidateOmegaPrecedence_Mission48BeforeFinalTrick_ReturnsMission48OmegaNotInLastTrick()
        {
            MissionObjective completedObjective = CreateObjective(FirstCardId, ObjectiveTokenType.None,
                ObjectiveStatus.Completed);
            MissionObjective omegaObjective = CreateObjective(SecondCardId, ObjectiveTokenType.Omega);
            List<MissionObjective> updatedObjectives = new List<MissionObjective> { completedObjective,
                omegaObjective };
            MissionEvaluationContext context = CreateContext(Mission48, FirstTrickNumber, updatedObjectives);

            MissionEvaluationResult result = MissionObjectiveEvaluator.ValidateOmegaPrecedence(context, omegaObjective,
                updatedObjectives);

            Assert.That(result.FailureCode, Is.EqualTo(MissionEvaluationFailureCode.Mission48OmegaNotInLastTrick));
        }

        [Test]
        public void ValidateOmegaPrecedence_Mission48InFinalTrickAfterOthersCompleted_ReturnsNull()
        {
            MissionObjective completedObjective = CreateObjective(FirstCardId, ObjectiveTokenType.None,
                ObjectiveStatus.Completed);
            MissionObjective omegaObjective = CreateObjective(SecondCardId, ObjectiveTokenType.Omega);
            List<MissionObjective> updatedObjectives = new List<MissionObjective> { completedObjective,
                omegaObjective };
            MissionEvaluationContext context = CreateContext(Mission48, TotalTricksThreePlayers, updatedObjectives);

            MissionEvaluationResult result = MissionObjectiveEvaluator.ValidateOmegaPrecedence(context, omegaObjective,
                updatedObjectives);

            Assert.That(result, Is.Null);
        }

        [Test]
        public void FailObjective_MatchingCardId_MarksObjectiveAsFailed()
        {
            List<MissionObjective> updatedObjectives = new List<MissionObjective>
            {
                CreateObjective(FirstCardId, ObjectiveTokenType.None)
            };

            MissionEvaluationResult result = MissionObjectiveEvaluator.FailObjective(updatedObjectives, FirstCardId,
                MissionFailureReasonCatalog.ObjectiveCapturedByWrongSeat);

            Assert.That(result.UpdatedObjectives[FirstObjectiveIndex].Status, Is.EqualTo(ObjectiveStatus.Failed));
        }

        [Test]
        public void FailObjective_UnknownCardId_LeavesExistingObjectivePending()
        {
            List<MissionObjective> updatedObjectives = new List<MissionObjective>
            {
                CreateObjective(FirstCardId, ObjectiveTokenType.None)
            };

            MissionEvaluationResult result = MissionObjectiveEvaluator.FailObjective(updatedObjectives, UnknownCardId,
                MissionFailureReasonCatalog.ObjectivesIncompleteAtMissionEnd);

            Assert.That(result.UpdatedObjectives[FirstObjectiveIndex].Status, Is.EqualTo(ObjectiveStatus.Pending));
        }

        [Test]
        public void ApplyCompletedObjectives_CapturedObjective_MarksStatusAsCompleted()
        {
            MissionObjective captured = CreateObjective(FirstCardId, ObjectiveTokenType.None);
            MissionObjective untouched = CreateObjective(SecondCardId, ObjectiveTokenType.None);
            List<MissionObjective> updatedObjectives = new List<MissionObjective> { captured, untouched };

            MissionObjectiveEvaluator.ApplyCompletedObjectives(CompletedTrickNumber, new[] { captured },
                updatedObjectives);

            Assert.That(updatedObjectives[FirstObjectiveIndex].Status, Is.EqualTo(ObjectiveStatus.Completed));
        }

        [Test]
        public void ApplyCompletedObjectives_CapturedObjective_RecordsCompletedAtTrickNumber()
        {
            MissionObjective captured = CreateObjective(FirstCardId, ObjectiveTokenType.None);
            List<MissionObjective> updatedObjectives = new List<MissionObjective> { captured };

            MissionObjectiveEvaluator.ApplyCompletedObjectives(CompletedTrickNumber, new[] { captured },
                updatedObjectives);

            Assert.That(updatedObjectives[FirstObjectiveIndex].CompletedAtTrickNumber,
                Is.EqualTo(CompletedTrickNumber));
        }

        [Test]
        public void ApplyCompletedObjectives_UncapturedObjective_RemainsPending()
        {
            MissionObjective captured = CreateObjective(FirstCardId, ObjectiveTokenType.None);
            MissionObjective untouched = CreateObjective(SecondCardId, ObjectiveTokenType.None);
            List<MissionObjective> updatedObjectives = new List<MissionObjective> { captured, untouched };

            MissionObjectiveEvaluator.ApplyCompletedObjectives(CompletedTrickNumber, new[] { captured },
                updatedObjectives);

            Assert.That(updatedObjectives[SecondObjectiveIndex].Status, Is.EqualTo(ObjectiveStatus.Pending));
        }

        [Test]
        public void ValidateOrderPrecedence_OrderTwoAfterOneCompleted_ReturnsNull()
        {
            MissionObjective orderOne = CreateObjective(FirstCardId, ObjectiveTokenType.OrderOne,
                ObjectiveStatus.Completed);
            MissionObjective orderTwo = CreateObjective(SecondCardId, ObjectiveTokenType.OrderTwo);
            List<MissionObjective> updatedObjectives = new List<MissionObjective> { orderOne, orderTwo };
            MissionEvaluationContext context = CreateContext(Mission01, CompletedTrickNumber, updatedObjectives);

            MissionEvaluationResult result = MissionObjectiveEvaluator.ValidateOrderPrecedence(context,
                new[] { orderTwo }, updatedObjectives);

            Assert.That(result, Is.Null);
        }

        [Test]
        public void ValidateNumericTokenPosition_OrderTwoWhenOneCompleted_ReturnsNull()
        {
            MissionObjective orderTwo = CreateObjective(SecondCardId, ObjectiveTokenType.OrderTwo);
            List<MissionObjective> updatedObjectives = new List<MissionObjective> { orderTwo };

            MissionEvaluationResult result = MissionObjectiveEvaluator.ValidateNumericTokenPosition(orderTwo,
                OneCompleted, updatedObjectives);

            Assert.That(result, Is.Null);
        }

        private static MissionObjective CreateObjective(int cardId, ObjectiveTokenType token,
            ObjectiveStatus status = ObjectiveStatus.Pending)
        {
            return new MissionObjective
            {
                CardId = cardId,
                AssignedSeat = SeatZero,
                Token = token,
                Status = status
            };
        }

        private static MissionEvaluationContext CreateContext(int missionNumber, int currentTrickNumber,
            IReadOnlyList<MissionObjective> objectives)
        {
            TrickCardPlay winningPlay = new TrickCardPlay
            {
                Seat = SeatZero,
                Card = DeckRuleSet.GetCardById(FirstCardId),
                PlayOrder = FirstPlayOrder
            };
            return new MissionEvaluationContext
            {
                Definition = MissionCatalog.GetMission(missionNumber),
                PlayerCount = ThreePlayers,
                CurrentTrickNumber = currentTrickNumber,
                TotalTricksInMission = TotalTricksThreePlayers,
                WinningPlay = winningPlay,
                CompletedTrickPlays = new[] { winningPlay },
                CurrentObjectives = objectives
            };
        }
    }
}
