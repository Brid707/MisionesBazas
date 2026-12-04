using Domain;
using NUnit.Framework;
using TrickTakingMissions.Rules.Enums;
using TrickTakingMissions.Rules.Models;
using TrickTakingMissions.Rules.Rules;

namespace Server.Domain.Tests
{
    [TestFixture]
    public sealed class TestsMissionEvaluationRules
    {
        [TestCase(0, MissionAttemptStatus.Succeeded)]
        [TestCase(1, MissionAttemptStatus.Failed)]
        public void EvaluateCompletedTrick_ObjectiveWinner_ReturnsExpectedStatus(int assignedSeat,
            MissionAttemptStatus expectedStatus)
        {
            MissionEvaluationContext context = CreateObjectiveCaptureContext(assignedSeat);

            MissionEvaluationResult result = MissionEvaluationRules.EvaluateCompletedTrick(context);

            Assert.That(result.OverallStatus, Is.EqualTo(expectedStatus));
        }

        [TestCase(0, MissionAttemptStatus.Succeeded)]
        [TestCase(1, MissionAttemptStatus.Failed)]
        public void EvaluateCompletedTrick_ObjectiveWinner_PreservesInputObjectives(int assignedSeat,
            MissionAttemptStatus expectedStatus)
        {
            MissionEvaluationContext context = CreateObjectiveCaptureContext(assignedSeat);

            MissionEvaluationRules.EvaluateCompletedTrick(context);

            Assert.That(context.CurrentObjectives[0].Status, Is.EqualTo(ObjectiveStatus.Pending));
        }

        [TestCase(ObjectiveTokenType.OrderOne, ObjectiveTokenType.OrderTwo,
            MissionEvaluationFailureCode.MultipleOrderedTokensInSameTrick)]
        [TestCase(ObjectiveTokenType.ArrowOne, ObjectiveTokenType.ArrowTwo,
            MissionEvaluationFailureCode.MultipleArrowTokensInSameTrick)]
        [TestCase(ObjectiveTokenType.Omega, ObjectiveTokenType.None,
            MissionEvaluationFailureCode.OmegaSimultaneousCompletion)]
        public void EvaluateCompletedTrick_ConflictingTokensInSameTrick_RejectsCompletion(ObjectiveTokenType firstToken,
            ObjectiveTokenType secondToken, MissionEvaluationFailureCode failureCode)
        {
            MissionEvaluationContext context = CreateConflictingTokensContext(firstToken, secondToken);

            MissionEvaluationResult result = MissionEvaluationRules.EvaluateCompletedTrick(context);

            Assert.That(result.FailureCode, Is.EqualTo(failureCode));
        }

        [TestCase(ObjectiveTokenType.OrderOne, ObjectiveTokenType.OrderTwo,
            MissionEvaluationFailureCode.MultipleOrderedTokensInSameTrick)]
        [TestCase(ObjectiveTokenType.ArrowOne, ObjectiveTokenType.ArrowTwo,
            MissionEvaluationFailureCode.MultipleArrowTokensInSameTrick)]
        [TestCase(ObjectiveTokenType.Omega, ObjectiveTokenType.None,
            MissionEvaluationFailureCode.OmegaSimultaneousCompletion)]
        public void EvaluateCompletedTrick_ConflictingTokensInSameTrick_FailsAttempt(ObjectiveTokenType firstToken,
            ObjectiveTokenType secondToken, MissionEvaluationFailureCode failureCode)
        {
            MissionEvaluationContext context = CreateConflictingTokensContext(firstToken, secondToken);

            MissionEvaluationResult result = MissionEvaluationRules.EvaluateCompletedTrick(context);

            Assert.That(result.OverallStatus, Is.EqualTo(MissionAttemptStatus.Failed));
        }

        private static MissionEvaluationContext CreateObjectiveCaptureContext(int assignedSeat)
        {
            var winningPlay = new TrickCardPlay { Seat = 0, Card = DeckRules.GetCardById(1), PlayOrder = 0 };
            return new MissionEvaluationContext
            {
                Definition = MissionCatalog.GetMission(1),
                PlayerCount = 3,
                CurrentTrickNumber = 1,
                TotalTricksInMission = 13,
                WinningPlay = winningPlay,
                CompletedTrickPlays = new[] { winningPlay },
                CurrentObjectives = new[]
                {
                    new MissionObjective { CardId = 1, AssignedSeat = assignedSeat }
                }
            };
        }

        private static MissionEvaluationContext CreateConflictingTokensContext(ObjectiveTokenType firstToken,
            ObjectiveTokenType secondToken)
        {
            var firstPlay = new TrickCardPlay { Seat = 0, Card = DeckRules.GetCardById(2), PlayOrder = 0 };
            var secondPlay = new TrickCardPlay { Seat = 1, Card = DeckRules.GetCardById(1), PlayOrder = 1 };
            return new MissionEvaluationContext
            {
                Definition = MissionCatalog.GetMission(1),
                PlayerCount = 3,
                CurrentTrickNumber = 1,
                TotalTricksInMission = 13,
                WinningPlay = firstPlay,
                CompletedTrickPlays = new[] { firstPlay, secondPlay },
                CurrentObjectives = new[]
                {
                    new MissionObjective { CardId = 2, AssignedSeat = 0, Token = firstToken },
                    new MissionObjective { CardId = 1, AssignedSeat = 0, Token = secondToken }
                }
            };
        }
    }
}
