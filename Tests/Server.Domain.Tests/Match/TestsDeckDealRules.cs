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
        private const int FirstOfficialCardId = 1;
        private const int FirstCardIndex = 0;
        private const int SecondCardIndex = 1;
        private const int MaximumHandSizeDifference = 1;
        private const int ExpectedSelectedSeatSpecialCards = 2;
        private const int ExpectedNormalCardsInThreePlayerHand = 12;

        private const int ZeroPlayers = 0;
        private const int TwoPlayers = 2;
        private const int ThreePlayers = 3;
        private const int FourPlayers = 4;
        private const int FivePlayers = 5;
        private const int ThreePlayerTrickCount = 13;
        private const int FourPlayerTrickCount = 10;

        private const int SeatZero = 0;
        private const int SeatOne = 1;
        private const int SeatTwo = 2;

        [TestCase(ThreePlayers, ThreePlayerTrickCount)]
        [TestCase(FourPlayers, FourPlayerTrickCount)]
        public void DealCards_SupportedPlayerCount_ContainsFortyCards(int playerCount, int trickCount)
        {
            IReadOnlyList<Card> deck = DeckRuleSet.CreateStandardDeck();

            MissionDeal deal = DeckDealRuleSet.DealCards(deck, playerCount);
            Card[] allCards = deal.HandsBySeat.SelectMany(hand => hand).ToArray();

            Assert.That(allCards.Length, Is.EqualTo(OfficialDeckCount));
        }

        [TestCase(ThreePlayers, ThreePlayerTrickCount)]
        [TestCase(FourPlayers, FourPlayerTrickCount)]
        public void DealCards_SupportedPlayerCount_ContainsEachOfficialCardOnce(int playerCount, int trickCount)
        {
            IReadOnlyList<Card> deck = DeckRuleSet.CreateStandardDeck();

            MissionDeal deal = DeckDealRuleSet.DealCards(deck, playerCount);
            Card[] allCards = deal.HandsBySeat.SelectMany(hand => hand).ToArray();

            Assert.That(allCards.Select(card => card.IdCard),
                Is.EquivalentTo(Enumerable.Range(FirstOfficialCardId, OfficialDeckCount)));
        }

        [TestCase(ThreePlayers, ThreePlayerTrickCount)]
        [TestCase(FourPlayers, FourPlayerTrickCount)]
        public void DealCards_SupportedPlayerCount_UsesCorrectTrickCount(int playerCount, int trickCount)
        {
            IReadOnlyList<Card> deck = DeckRuleSet.CreateStandardDeck();

            MissionDeal deal = DeckDealRuleSet.DealCards(deck, playerCount);

            Assert.That(deal.TotalTricksInMission, Is.EqualTo(trickCount));
        }

        [TestCase(ThreePlayers, ThreePlayerTrickCount)]
        [TestCase(FourPlayers, FourPlayerTrickCount)]
        public void DealCards_SupportedPlayerCount_BalancesHandSizes(int playerCount, int trickCount)
        {
            IReadOnlyList<Card> deck = DeckRuleSet.CreateStandardDeck();

            MissionDeal deal = DeckDealRuleSet.DealCards(deck, playerCount);

            Assert.That(deal.HandsBySeat.Max(hand => hand.Count) - deal.HandsBySeat.Min(hand => hand.Count),
                Is.LessThanOrEqualTo(MaximumHandSizeDifference));
        }

        [TestCase(ThreePlayers, ThreePlayerTrickCount)]
        [TestCase(FourPlayers, FourPlayerTrickCount)]
        public void DealCards_SupportedPlayerCount_AssignsCaptainToHighestSpecialCard(int playerCount, int trickCount)
        {
            IReadOnlyList<Card> deck = DeckRuleSet.CreateStandardDeck();

            MissionDeal deal = DeckDealRuleSet.DealCards(deck, playerCount);

            Assert.That(deal.HandsBySeat[deal.CaptainSeat].Any(card => card.Suit == CardSuit.Special
                && card.SpecialSymbol == SpecialCardSymbol.Spade), Is.True);
        }

        [TestCase(SeatZero)]
        [TestCase(SeatOne)]
        [TestCase(SeatTwo)]
        public void DealCards_ThreePlayers_PlacesAdditionalSpecialCardAtSelectedSeat(int selectedSeat)
        {
            IReadOnlyList<Card> deck = DeckRuleSet.CreateStandardDeck();

            MissionDeal deal = DeckDealRuleSet.DealCards(deck, ThreePlayers, selectedSeat);

            Assert.That(deal.HandsBySeat[selectedSeat].Count(card => card.Suit == CardSuit.Special),
                Is.EqualTo(ExpectedSelectedSeatSpecialCards));
        }

        [TestCase(SeatZero)]
        [TestCase(SeatOne)]
        [TestCase(SeatTwo)]
        public void DealCards_ThreePlayers_DealsTwelveNormalCardsPerPlayer(int selectedSeat)
        {
            IReadOnlyList<Card> deck = DeckRuleSet.CreateStandardDeck();

            MissionDeal deal = DeckDealRuleSet.DealCards(deck, ThreePlayers, selectedSeat);

            Assert.That(deal.HandsBySeat.Select(hand => hand.Count(card => card.Suit != CardSuit.Special)),
                Is.All.EqualTo(ExpectedNormalCardsInThreePlayerHand));
        }

        [TestCase(ZeroPlayers)]
        [TestCase(TwoPlayers)]
        [TestCase(FivePlayers)]
        public void DealCards_UnsupportedPlayerCount_RejectsBeforeDealing(int playerCount)
        {
            TestDelegate dealCards = () => DeckDealRuleSet.DealCards(DeckRuleSet.CreateStandardDeck(), playerCount);

            Assert.That(dealCards, Throws.TypeOf<ArgumentOutOfRangeException>());
        }

        [Test]
        public void DealCards_DuplicatedCard_RejectsInvalidDeck()
        {
            Card[] malformedDeck = DeckRuleSet.CreateStandardDeck().ToArray();
            malformedDeck[SecondCardIndex] = malformedDeck[FirstCardIndex];

            TestDelegate dealCards = () => DeckDealRuleSet.DealCards(malformedDeck, FourPlayers);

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
