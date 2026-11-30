using System;
using System.Collections.Generic;
using System.Linq;
using Domain;
using NUnit.Framework;
using TrickTakingMissions.Rules.Enums;
using TrickTakingMissions.Rules.Models;
using TrickTakingMissions.Rules.Rules;

namespace Server.Domain.Tests
{
    [TestFixture]
    public sealed class TestsMissionRules
    {
        private const int NormalCardCount = 36;
        private const int OfficialDeckCount = 40;
        private const int ReproducibleTestSeed = 173;

        [TestCase(3, 13)]
        [TestCase(4, 10)]
        public void DealCards_SupportedPlayers_ConservesEveryCardExactlyOnce(int playerCount, int trickCount)
        {
            MissionDeal deal = DeckDealRules.DealCards(DeckRules.CreateStandardDeck(), playerCount);
            Card[] allCards = deal.HandsBySeat.SelectMany(hand => hand).ToArray();
            Assert.That(allCards.Length, Is.EqualTo(OfficialDeckCount));
            Assert.That(allCards.Select(card => card.IdCard), Is.EquivalentTo(Enumerable.Range(1, OfficialDeckCount)));
            Assert.That(deal.TotalTricksInMission, Is.EqualTo(trickCount));
            Assert.That(deal.HandsBySeat.Max(hand => hand.Count) - deal.HandsBySeat.Min(hand => hand.Count),
                Is.LessThanOrEqualTo(1));
            Assert.That(deal.HandsBySeat[deal.CaptainSeat].Any(card =>
                card.Suit == CardSuit.Special && card.SpecialSymbol == SpecialCardSymbol.Spade), Is.True);
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void DealCards_ThreePlayers_AdditionalSpecialCardFollowsSelectedSeat(int selectedSeat)
        {
            MissionDeal deal = DeckDealRules.DealCards(DeckRules.CreateStandardDeck(), 3, selectedSeat);
            Assert.That(deal.HandsBySeat[selectedSeat].Count(card => card.Suit == CardSuit.Special), Is.EqualTo(2));
            Assert.That(deal.HandsBySeat.Select(hand => hand.Count(card => card.Suit != CardSuit.Special)),
                Is.All.EqualTo(12));
        }

        [TestCase(0)]
        [TestCase(2)]
        [TestCase(5)]
        public void DealCards_UnsupportedPlayerCount_RejectsBeforeDealing(int playerCount)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                DeckDealRules.DealCards(DeckRules.CreateStandardDeck(), playerCount));
        }

        [Test]
        public void DealCards_DuplicatedCard_RejectsInvalidDeck()
        {
            var malformedDeck = DeckRules.CreateStandardDeck().ToArray();
            malformedDeck[1] = malformedDeck[0];
            Assert.Throws<ArgumentException>(() => DeckDealRules.DealCards(malformedDeck, 4));
        }

        [Test]
        public void ShuffleDeck_DoesNotMutateSourceOrLoseCards()
        {
            IReadOnlyList<Card> originalDeck = DeckRules.CreateStandardDeck();
            int[] originalIds = originalDeck.Select(card => card.IdCard).ToArray();
            IReadOnlyList<Card> shuffledDeck = DeckDealRules.ShuffleDeck(originalDeck,
                new Random(ReproducibleTestSeed));
            Assert.That(originalDeck.Select(card => card.IdCard), Is.EqualTo(originalIds));
            Assert.That(shuffledDeck.Select(card => card.IdCard), Is.EquivalentTo(originalIds));
            Assert.That(shuffledDeck, Is.Not.SameAs(originalDeck));
        }

        private static IEnumerable<int> AllMissionNumbers => Enumerable.Range(1, 50);

        [TestCaseSource(nameof(AllMissionNumbers))]
        public void DrawObjectives_AllFiftyDefinitions_HaveDistinctNormalCardsAndPendingOwnership(int missionNumber)
        {
            MissionDefinition definition = MissionCatalog.GetMission(missionNumber);
            IReadOnlyList<MissionObjective> objectives = MissionObjectiveDealRules.DrawObjectives(definition,
                new Random(ReproducibleTestSeed));
            Assert.That(definition.MissionNumber, Is.EqualTo(missionNumber));
            Assert.That(objectives.Count, Is.EqualTo(definition.ObjectiveCardCount));
            Assert.That(objectives.Select(objective => objective.CardId).Distinct().Count(),
                Is.EqualTo(objectives.Count));
            Assert.That(objectives.All(objective => objective.CardId >= 1 && objective.CardId <= NormalCardCount),
                Is.True);
            Assert.That(objectives.All(objective => objective.AssignedSeat == null &&
                objective.Status == ObjectiveStatus.Pending && objective.CompletedAtTrickNumber == null), Is.True);
            Assert.That(objectives.Take(definition.Tokens.Count).Select(objective => objective.Token),
                Is.EqualTo(definition.Tokens));
        }

        [Test]
        public void CreateObjectives_DuplicateNormalCard_RejectsMalformedObjectiveDeck()
        {
            int[] duplicatedIds = Enumerable.Repeat(1, NormalCardCount).ToArray();
            Assert.Throws<ArgumentException>(() =>
                MissionObjectiveDealRules.CreateObjectives(MissionCatalog.GetMission(1), duplicatedIds));
        }

        [TestCase(0, MissionAttemptStatus.Succeeded)]
        [TestCase(1, MissionAttemptStatus.Failed)]
        public void EvaluateCompletedTrick_ObjectiveWinner_DeterminesMissionResult(int assignedSeat,
            MissionAttemptStatus expectedStatus)
        {
            var winningPlay = new TrickCardPlay { Seat = 0, Card = DeckRules.GetCardById(1), PlayOrder = 0 };
            var context = new MissionEvaluationContext
            {
                Definition = MissionCatalog.GetMission(1), PlayerCount = 3,
                CurrentTrickNumber = 1, TotalTricksInMission = 13, WinningPlay = winningPlay,
                CompletedTrickPlays = new[] { winningPlay },
                CurrentObjectives = new[] { new MissionObjective { CardId = 1, AssignedSeat = assignedSeat } }
            };
            MissionEvaluationResult result = MissionEvaluationRules.EvaluateCompletedTrick(context);
            Assert.That(result.OverallStatus, Is.EqualTo(expectedStatus));
            Assert.That(context.CurrentObjectives[0].Status, Is.EqualTo(ObjectiveStatus.Pending));
        }
        [TestCase(ObjectiveTokenType.OrderOne, ObjectiveTokenType.OrderTwo,
            MissionEvaluationFailureCode.MultipleOrderedTokensInSameTrick)]
        [TestCase(ObjectiveTokenType.ArrowOne, ObjectiveTokenType.ArrowTwo,
            MissionEvaluationFailureCode.MultipleArrowTokensInSameTrick)]
        [TestCase(ObjectiveTokenType.Omega, ObjectiveTokenType.None,
            MissionEvaluationFailureCode.OmegaSimultaneousCompletion)]
        public void EvaluateCompletedTrick_ConflictingTokensInSameTrick_RejectsCompletion(
            ObjectiveTokenType firstToken, ObjectiveTokenType secondToken, MissionEvaluationFailureCode failureCode)
        {
            var firstPlay = new TrickCardPlay { Seat = 0, Card = DeckRules.GetCardById(2), PlayOrder = 0 };
            var secondPlay = new TrickCardPlay { Seat = 1, Card = DeckRules.GetCardById(1), PlayOrder = 1 };
            var context = new MissionEvaluationContext
            {
                Definition = MissionCatalog.GetMission(1), PlayerCount = 3,
                CurrentTrickNumber = 1, TotalTricksInMission = 13, WinningPlay = firstPlay,
                CompletedTrickPlays = new[] { firstPlay, secondPlay },
                CurrentObjectives = new[]
                {
                    new MissionObjective { CardId = 2, AssignedSeat = 0, Token = firstToken },
                    new MissionObjective { CardId = 1, AssignedSeat = 0, Token = secondToken }
                }
            };
            MissionEvaluationResult result = MissionEvaluationRules.EvaluateCompletedTrick(context);
            Assert.That(result.OverallStatus, Is.EqualTo(MissionAttemptStatus.Failed));
            Assert.That(result.FailureCode, Is.EqualTo(failureCode));
        }

        [TestCase(1, 5, 2)]
        [TestCase(5, 5, 5)]
        [TestCase(49, 50, 50)]
        [TestCase(50, 50, 50)]
        public void AdvanceMission_RespectsSequentialOrderAndConfiguredLimit(int mission, int target, int expected)
        {
            Assert.That(MissionProgressionRules.AdvanceToNextMission(mission, target), Is.EqualTo(expected));
        }

        [TestCase(0)]
        [TestCase(int.MaxValue)]
        public void RestartAttempt_InvalidCounter_RejectsOverflowOrInvalidAttempt(int attemptNumber)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => MissionProgressionRules.RestartAttempt(attemptNumber));
        }

        [TestCase(59, false)]
        [TestCase(60, true)]
        [TestCase(61, true)]
        public void Disconnection_GracePeriod_HasExactBoundary(int elapsedSeconds, bool expectedExpired)
        {
            var disconnectedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            Assert.That(DisconnectionPolicyRules.HasGracePeriodExpired(disconnectedAt,
                disconnectedAt.AddSeconds(elapsedSeconds)), Is.EqualTo(expectedExpired));
        }
    }
}
