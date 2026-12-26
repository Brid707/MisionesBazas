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
    public sealed class TestsDeckDealRules
    {
        private const int OfficialDeckCount = 40;
        private const int ReproducibleTestSeed = 173;

        [TestCase(3, 13)]
        [TestCase(4, 10)]
        public void DealCards_SupportedPlayerCount_ContainsFortyCards(int playerCount, int trickCount)
        {
            IReadOnlyList<Card> deck = DeckRuleSet.CreateStandardDeck();
            MissionDeal deal = DeckDealRuleSet.DealCards(deck, playerCount);

            Card[] allCards = deal.HandsBySeat.SelectMany(hand => hand).ToArray();

            Assert.That(allCards.Length, Is.EqualTo(OfficialDeckCount));
        }

        [TestCase(3, 13)]
        [TestCase(4, 10)]
        public void DealCards_SupportedPlayerCount_ContainsEachOfficialCardOnce(int playerCount, int trickCount)
        {
            IReadOnlyList<Card> deck = DeckRuleSet.CreateStandardDeck();
            MissionDeal deal = DeckDealRuleSet.DealCards(deck, playerCount);

            Card[] allCards = deal.HandsBySeat.SelectMany(hand => hand).ToArray();

            Assert.That(allCards.Select(card => card.IdCard), Is.EquivalentTo(Enumerable.Range(1, OfficialDeckCount)));
        }

        [TestCase(3, 13)]
        [TestCase(4, 10)]
        public void DealCards_SupportedPlayerCount_UsesCorrectTrickCount(int playerCount, int trickCount)
        {
            IReadOnlyList<Card> deck = DeckRuleSet.CreateStandardDeck();

            MissionDeal deal = DeckDealRuleSet.DealCards(deck, playerCount);

            Assert.That(deal.TotalTricksInMission, Is.EqualTo(trickCount));
        }

        [TestCase(3, 13)]
        [TestCase(4, 10)]
        public void DealCards_SupportedPlayerCount_BalancesHandSizes(int playerCount, int trickCount)
        {
            IReadOnlyList<Card> deck = DeckRuleSet.CreateStandardDeck();

            MissionDeal deal = DeckDealRuleSet.DealCards(deck, playerCount);

            Assert.That(deal.HandsBySeat.Max(hand => hand.Count) - deal.HandsBySeat.Min(hand => hand.Count),
                Is.LessThanOrEqualTo(1));
        }

        [TestCase(3, 13)]
        [TestCase(4, 10)]
        public void DealCards_SupportedPlayerCount_AssignsCaptainToHighestSpecialCard(int playerCount, int trickCount)
        {
            IReadOnlyList<Card> deck = DeckRuleSet.CreateStandardDeck();

            MissionDeal deal = DeckDealRuleSet.DealCards(deck, playerCount);

            Assert.That(deal.HandsBySeat[deal.CaptainSeat].Any(card => card.Suit == CardSuit.Special
                && card.SpecialSymbol == SpecialCardSymbol.Spade), Is.True);
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void DealCards_ThreePlayers_PlacesAdditionalSpecialCardAtSelectedSeat(int selectedSeat)
        {
            IReadOnlyList<Card> deck = DeckRuleSet.CreateStandardDeck();

            MissionDeal deal = DeckDealRuleSet.DealCards(deck, 3, selectedSeat);

            Assert.That(deal.HandsBySeat[selectedSeat].Count(card => card.Suit == CardSuit.Special), Is.EqualTo(2));
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void DealCards_ThreePlayers_DealsTwelveNormalCardsPerPlayer(int selectedSeat)
        {
            IReadOnlyList<Card> deck = DeckRuleSet.CreateStandardDeck();

            MissionDeal deal = DeckDealRuleSet.DealCards(deck, 3, selectedSeat);

            Assert.That(deal.HandsBySeat.Select(hand => hand.Count(card => card.Suit != CardSuit.Special)),
                Is.All.EqualTo(12));
        }

        [TestCase(0)]
        [TestCase(2)]
        [TestCase(5)]
        public void DealCards_UnsupportedPlayerCount_RejectsBeforeDealing(int playerCount)
        {
            TestDelegate dealCards = () => DeckDealRuleSet.DealCards(DeckRuleSet.CreateStandardDeck(), playerCount);

            Assert.That(dealCards, Throws.TypeOf<ArgumentOutOfRangeException>());
        }

        [Test]
        public void DealCards_DuplicatedCard_RejectsInvalidDeck()
        {
            Card[] malformedDeck = DeckRuleSet.CreateStandardDeck().ToArray();
            malformedDeck[1] = malformedDeck[0];

            TestDelegate dealCards = () => DeckDealRuleSet.DealCards(malformedDeck, 4);

            Assert.That(dealCards, Throws.TypeOf<ArgumentException>());
        }

        [Test]
        public void ShuffleDeck_OfficialDeck_PreservesSourceOrder()
        {
            IReadOnlyList<Card> originalDeck = DeckRuleSet.CreateStandardDeck();
            int[] originalIds = originalDeck.Select(card => card.IdCard).ToArray();

            DeckDealRuleSet.ShuffleDeck(originalDeck, new Random(ReproducibleTestSeed));

            Assert.That(originalDeck.Select(card => card.IdCard), Is.EqualTo(originalIds));
        }

        [Test]
        public void ShuffleDeck_OfficialDeck_PreservesEveryCard()
        {
            IReadOnlyList<Card> originalDeck = DeckRuleSet.CreateStandardDeck();
            int[] originalIds = originalDeck.Select(card => card.IdCard).ToArray();

            IReadOnlyList<Card> shuffledDeck = DeckDealRuleSet.ShuffleDeck(originalDeck,
                new Random(ReproducibleTestSeed));

            Assert.That(shuffledDeck.Select(card => card.IdCard), Is.EquivalentTo(originalIds));
        }

        [Test]
        public void ShuffleDeck_OfficialDeck_ReturnsIndependentCollection()
        {
            IReadOnlyList<Card> originalDeck = DeckRuleSet.CreateStandardDeck();

            IReadOnlyList<Card> shuffledDeck = DeckDealRuleSet.ShuffleDeck(originalDeck,
                new Random(ReproducibleTestSeed));

            Assert.That(shuffledDeck, Is.Not.SameAs(originalDeck));
        }
    }
}
