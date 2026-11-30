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
        private static IEnumerable<int> AllMissionNumbers => Enumerable.Range(1, 50);

        [TestCase(3, 13)]
        [TestCase(4, 10)]
        public void DealCards_SupportedPlayerCount_ContainsFortyCards(int playerCount, int trickCount)
        {
            IReadOnlyList<Card> deck = DeckRules.CreateStandardDeck();
            MissionDeal deal = DeckDealRules.DealCards(deck, playerCount);

            Card[] allCards = deal.HandsBySeat.SelectMany(hand => hand).ToArray();

            Assert.That(allCards.Length, Is.EqualTo(OfficialDeckCount));
        }

        [TestCase(3, 13)]
        [TestCase(4, 10)]
        public void DealCards_SupportedPlayerCount_ContainsEachOfficialCardOnce(int playerCount, int trickCount)
        {
            IReadOnlyList<Card> deck = DeckRules.CreateStandardDeck();
            MissionDeal deal = DeckDealRules.DealCards(deck, playerCount);

            Card[] allCards = deal.HandsBySeat.SelectMany(hand => hand).ToArray();

            Assert.That(allCards.Select(card => card.IdCard), Is.EquivalentTo(Enumerable.Range(1, OfficialDeckCount)));
        }

        [TestCase(3, 13)]
        [TestCase(4, 10)]
        public void DealCards_SupportedPlayerCount_UsesCorrectTrickCount(int playerCount, int trickCount)
        {
            IReadOnlyList<Card> deck = DeckRules.CreateStandardDeck();
            MissionDeal deal = DeckDealRules.DealCards(deck, playerCount);

            Card[] allCards = deal.HandsBySeat.SelectMany(hand => hand).ToArray();

            Assert.That(deal.TotalTricksInMission, Is.EqualTo(trickCount));
        }

        [TestCase(3, 13)]
        [TestCase(4, 10)]
        public void DealCards_SupportedPlayerCount_BalancesHandSizes(int playerCount, int trickCount)
        {
            IReadOnlyList<Card> deck = DeckRules.CreateStandardDeck();
            MissionDeal deal = DeckDealRules.DealCards(deck, playerCount);

            Card[] allCards = deal.HandsBySeat.SelectMany(hand => hand).ToArray();

            Assert.That(deal.HandsBySeat.Max(hand => hand.Count) - deal.HandsBySeat.Min(hand => hand.Count),
                Is.LessThanOrEqualTo(1));
        }

        [TestCase(3, 13)]
        [TestCase(4, 10)]
        public void DealCards_SupportedPlayerCount_AssignsCaptainToHighestSpecialCard(int playerCount, int trickCount)
        {
            IReadOnlyList<Card> deck = DeckRules.CreateStandardDeck();
            MissionDeal deal = DeckDealRules.DealCards(deck, playerCount);

            Card[] allCards = deal.HandsBySeat.SelectMany(hand => hand).ToArray();

            Assert.That(deal.HandsBySeat[deal.CaptainSeat].Any(card => card.Suit == CardSuit.Special && card
                .SpecialSymbol == SpecialCardSymbol.Spade), Is.True);
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void DealCards_ThreePlayers_PlacesAdditionalSpecialCardAtSelectedSeat(int selectedSeat)
        {
            IReadOnlyList<Card> deck = DeckRules.CreateStandardDeck();

            MissionDeal deal = DeckDealRules.DealCards(deck, 3, selectedSeat);

            Assert.That(deal.HandsBySeat[selectedSeat].Count(card => card.Suit == CardSuit.Special), Is.EqualTo(2));
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void DealCards_ThreePlayers_DealsTwelveNormalCardsPerPlayer(int selectedSeat)
        {
            IReadOnlyList<Card> deck = DeckRules.CreateStandardDeck();

            MissionDeal deal = DeckDealRules.DealCards(deck, 3, selectedSeat);

            Assert.That(deal.HandsBySeat.Select(hand => hand.Count(card => card.Suit != CardSuit.Special)),
                Is.All.EqualTo(12));
        }

        [Test]
        public void ShuffleDeck_OfficialDeck_PreservesSourceOrder()
        {
            IReadOnlyList<Card> originalDeck = DeckRules.CreateStandardDeck();
            int[] originalIds = originalDeck.Select(card => card.IdCard).ToArray();

            IReadOnlyList<Card> shuffledDeck = DeckDealRules.ShuffleDeck(originalDeck,
                new Random(ReproducibleTestSeed));

            Assert.That(originalDeck.Select(card => card.IdCard), Is.EqualTo(originalIds));
        }

        [Test]
        public void ShuffleDeck_OfficialDeck_PreservesEveryCard()
        {
            IReadOnlyList<Card> originalDeck = DeckRules.CreateStandardDeck();
            int[] originalIds = originalDeck.Select(card => card.IdCard).ToArray();

            IReadOnlyList<Card> shuffledDeck = DeckDealRules.ShuffleDeck(originalDeck,
                new Random(ReproducibleTestSeed));

            Assert.That(shuffledDeck.Select(card => card.IdCard), Is.EquivalentTo(originalIds));
        }

        [Test]
        public void ShuffleDeck_OfficialDeck_ReturnsIndependentCollection()
        {
            IReadOnlyList<Card> originalDeck = DeckRules.CreateStandardDeck();
            int[] originalIds = originalDeck.Select(card => card.IdCard).ToArray();

            IReadOnlyList<Card> shuffledDeck = DeckDealRules.ShuffleDeck(originalDeck,
                new Random(ReproducibleTestSeed));

            Assert.That(shuffledDeck, Is.Not.SameAs(originalDeck));
        }

        [TestCaseSource(nameof(AllMissionNumbers))]
        public void DrawObjectives_AllFiftyDefinitions_PreservesMissionNumber(int missionNumber)
        {
            MissionDefinition definition = MissionCatalog.GetMission(missionNumber);

            IReadOnlyList<MissionObjective> objectives = MissionObjectiveDealRules.DrawObjectives(definition,
                new Random(ReproducibleTestSeed));

            Assert.That(definition.MissionNumber, Is.EqualTo(missionNumber));
        }

        [TestCaseSource(nameof(AllMissionNumbers))]
        public void DrawObjectives_AllFiftyDefinitions_DrawsConfiguredObjectiveCount(int missionNumber)
        {
            MissionDefinition definition = MissionCatalog.GetMission(missionNumber);

            IReadOnlyList<MissionObjective> objectives = MissionObjectiveDealRules.DrawObjectives(definition,
                new Random(ReproducibleTestSeed));

            Assert.That(objectives.Count, Is.EqualTo(definition.ObjectiveCardCount));
        }

        [TestCaseSource(nameof(AllMissionNumbers))]
        public void DrawObjectives_AllFiftyDefinitions_DrawsDistinctObjectives(int missionNumber)
        {
            MissionDefinition definition = MissionCatalog.GetMission(missionNumber);

            IReadOnlyList<MissionObjective> objectives = MissionObjectiveDealRules.DrawObjectives(definition,
                new Random(ReproducibleTestSeed));

            Assert.That(objectives.Select(objective => objective.CardId).Distinct().Count(),
                Is.EqualTo(objectives.Count));
        }

        [TestCaseSource(nameof(AllMissionNumbers))]
        public void DrawObjectives_AllFiftyDefinitions_ExcludesSpecialCards(int missionNumber)
        {
            MissionDefinition definition = MissionCatalog.GetMission(missionNumber);

            IReadOnlyList<MissionObjective> objectives = MissionObjectiveDealRules.DrawObjectives(definition,
                new Random(ReproducibleTestSeed));

            Assert.That(objectives.All(objective => objective.CardId >= 1 && objective.CardId <= NormalCardCount),
                Is.True);
        }

        [TestCaseSource(nameof(AllMissionNumbers))]
        public void DrawObjectives_AllFiftyDefinitions_StartsWithUnassignedPendingObjectives(int missionNumber)
        {
            MissionDefinition definition = MissionCatalog.GetMission(missionNumber);

            IReadOnlyList<MissionObjective> objectives = MissionObjectiveDealRules.DrawObjectives(definition,
                new Random(ReproducibleTestSeed));

            Assert.That(objectives.All(objective => objective.AssignedSeat == null && objective.Status
                == ObjectiveStatus.Pending && objective.CompletedAtTrickNumber == null), Is.True);
        }

        [TestCaseSource(nameof(AllMissionNumbers))]
        public void DrawObjectives_AllFiftyDefinitions_AssignsConfiguredTokens(int missionNumber)
        {
            MissionDefinition definition = MissionCatalog.GetMission(missionNumber);

            IReadOnlyList<MissionObjective> objectives = MissionObjectiveDealRules.DrawObjectives(definition,
                new Random(ReproducibleTestSeed));

            Assert.That(objectives.Take(definition.Tokens.Count).Select(objective => objective.Token),
                Is.EqualTo(definition.Tokens));
        }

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

            MissionEvaluationResult result = MissionEvaluationRules.EvaluateCompletedTrick(context);

            Assert.That(context.CurrentObjectives[0].Status, Is.EqualTo(ObjectiveStatus.Pending));
        }

        [TestCase(0)]
        [TestCase(2)]
        [TestCase(5)]
        public void DealCards_UnsupportedPlayerCount_RejectsBeforeDealing(int playerCount)
        {

            Assert.That((TestDelegate)(() => DeckDealRules.DealCards(DeckRules.CreateStandardDeck(), playerCount)),
                Throws.TypeOf<ArgumentOutOfRangeException>());
        }

        [Test]
        public void DealCards_DuplicatedCard_RejectsInvalidDeck()
        {
            Card[] malformedDeck = DeckRules.CreateStandardDeck().ToArray();

            malformedDeck[1] = malformedDeck[0];

            Assert.That((TestDelegate)(() => DeckDealRules.DealCards(malformedDeck, 4)),
                Throws.TypeOf<ArgumentException>());
        }

        [Test]
        public void CreateObjectives_DuplicateNormalCard_RejectsMalformedObjectiveDeck()
        {

            int[] duplicatedIds = Enumerable.Repeat(1, NormalCardCount).ToArray();

            Assert.That((TestDelegate)(() => MissionObjectiveDealRules.CreateObjectives(MissionCatalog
                .GetMission(1), duplicatedIds)), Throws.TypeOf<ArgumentException>());
        }

        public void EvaluateCompletedTrick_ConflictingTokensInSameTrick_RejectsCompletion(
            ObjectiveTokenType firstToken, ObjectiveTokenType secondToken, MissionEvaluationFailureCode failureCode)
        {
            var firstPlay = new TrickCardPlay

            {
                Seat = 0,
                Card = DeckRules.GetCardById(2),
                PlayOrder = 0
            };
            var secondPlay = new TrickCardPlay

            {
                Seat = 1,
                Card = DeckRules.GetCardById(1),
                PlayOrder = 1
            };
            var context = new MissionEvaluationContext

            {
                Definition = MissionCatalog.GetMission(1),
                PlayerCount = 3,
                CurrentTrickNumber = 1,
                TotalTricksInMission = 13,
                WinningPlay = firstPlay,
                CompletedTrickPlays = new[]
                {
                    firstPlay,
                    secondPlay
                },
                CurrentObjectives = new[]
                {
                    new MissionObjective

                    {
                        CardId = 2,
                        AssignedSeat = 0,
                        Token = firstToken
                    },
                    new MissionObjective

                    {
                        CardId = 1,
                        AssignedSeat = 0,
                        Token = secondToken
                    }
                }
            };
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
            var firstPlay = new TrickCardPlay
            {
                Seat = 0,
                Card = DeckRules.GetCardById(2),
                PlayOrder = 0
            };
            var secondPlay = new TrickCardPlay
            {
                Seat = 1,
                Card = DeckRules.GetCardById(1),
                PlayOrder = 1
            };
            var context = new MissionEvaluationContext
            {
                Definition = MissionCatalog.GetMission(1),
                PlayerCount = 3,
                CurrentTrickNumber = 1,
                TotalTricksInMission = 13,
                WinningPlay = firstPlay,
                CompletedTrickPlays = new[]
                {
                    firstPlay,
                    secondPlay
                },
                CurrentObjectives = new[]
                {
                    new MissionObjective
                    {
                        CardId = 2,
                        AssignedSeat = 0,
                        Token = firstToken
                    },
                    new MissionObjective
                    {
                        CardId = 1,
                        AssignedSeat = 0,
                        Token = secondToken
                    }
                }
            };

            MissionEvaluationResult result = MissionEvaluationRules.EvaluateCompletedTrick(context);

            Assert.That(result.OverallStatus, Is.EqualTo(MissionAttemptStatus.Failed));
        }

        [TestCase(1, 5, 2)]
        [TestCase(5, 5, 5)]
        [TestCase(49, 50, 50)]
        [TestCase(50, 50, 50)]
        public void AdvanceToNextMission_ConfiguredMission_RespectsSequentialLimit(int mission, int target,
            int expected)
        {

            Assert.That(MissionProgressionRules.AdvanceToNextMission(mission, target), Is.EqualTo(expected));
        }

        [TestCase(0)]
        [TestCase(int.MaxValue)]
        public void RestartAttempt_InvalidCounter_RejectsOverflowOrInvalidAttempt(int attemptNumber)
        {

            Assert.That((TestDelegate)(() => MissionProgressionRules.RestartAttempt(attemptNumber)),
                Throws.TypeOf<ArgumentOutOfRangeException>());
        }

        [TestCase(59, false)]
        [TestCase(60, true)]
        [TestCase(61, true)]
        public void Disconnection_GracePeriod_HasExactBoundary(int elapsedSeconds, bool shouldHaveExpired)
        {

            var disconnectedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

            Assert.That(DisconnectionPolicyRules.HasGracePeriodExpired(disconnectedAt,
                disconnectedAt.AddSeconds(elapsedSeconds)), Is.EqualTo(shouldHaveExpired));
        }

        private static MissionEvaluationContext CreateObjectiveCaptureContext(int assignedSeat)
        {
            var winningPlay = new TrickCardPlay

            {
                Seat = 0,
                Card = DeckRules.GetCardById(1),
                PlayOrder = 0
            };
            return new MissionEvaluationContext

            {
                Definition = MissionCatalog.GetMission(1),
                PlayerCount = 3,
                CurrentTrickNumber = 1,
                TotalTricksInMission = 13,
                WinningPlay = winningPlay,
                CompletedTrickPlays = new[]
                {
                    winningPlay
                },
                CurrentObjectives = new[]
                {
                    new MissionObjective

                    {
                        CardId = 1,
                        AssignedSeat = assignedSeat
                    }
                }
            };
        }
    }
}
