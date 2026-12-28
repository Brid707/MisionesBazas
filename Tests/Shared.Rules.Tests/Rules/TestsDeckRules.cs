using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TrickTakingMissions.Rules.Enums;
using TrickTakingMissions.Rules.Models;
using TrickTakingMissions.Rules.Rules;

namespace Shared.Rules.Tests.Rules
{
    [TestFixture]
    public sealed class TestsDeckRules
    {
        private const int NormalCardsPerSuit = 9;
        private const int NormalCardCount = 36;
        private const int SpecialCardCount = 4;
        private const int MinimumNormalNumber = 1;
        private const int MaximumNormalNumber = 9;
        private const int SpecialCardNumber = 0;
        private const int DiamondOneCardId = 1;
        private const int DiamondNineCardId = 9;
        private const int ClubOneCardId = 10;
        private const int HeartOneCardId = 19;
        private const int SpadeOneCardId = 28;
        private const int SpadeNineCardId = 36;
        private const int SpecialSpadeCardId = 37;
        private const int SpecialHeartCardId = 38;
        private const int SpecialClubCardId = 39;
        private const int SpecialDiamondCardId = 40;
        private const int NegativeInvalidCardId = -1;
        private const int ZeroInvalidCardId = 0;
        private const int AboveMaximumCardId = 41;

        private static readonly SpecialCardSymbol[] OfficialSpecialSymbols =
        {
            SpecialCardSymbol.Spade, SpecialCardSymbol.Heart, SpecialCardSymbol.Club, SpecialCardSymbol.Diamond
        };

        [Test]
        public void CreateStandardDeck_Called_ContainsFortyCards()
        {
            IReadOnlyList<Card> deck = DeckRuleSet.CreateStandardDeck();

            Assert.That(deck.Count, Is.EqualTo(DeckRuleSet.TotalDeckSize));
        }

        [Test]
        public void CreateStandardDeck_Called_AssignsConsecutiveCardIds()
        {
            IReadOnlyList<Card> deck = DeckRuleSet.CreateStandardDeck();

            Assert.That(deck.Select(card => card.IdCard),
                Is.EqualTo(Enumerable.Range(DeckRuleSet.MinimumCardId, DeckRuleSet.TotalDeckSize)));
        }

        [Test]
        public void CreateStandardDeck_Called_ContainsThirtySixNormalCards()
        {
            IReadOnlyList<Card> deck = DeckRuleSet.CreateStandardDeck();

            Assert.That(deck.Count(card => card.Suit != CardSuit.Special), Is.EqualTo(NormalCardCount));
        }

        [TestCase(CardSuit.Diamond)]
        [TestCase(CardSuit.Club)]
        [TestCase(CardSuit.Heart)]
        [TestCase(CardSuit.Spade)]
        public void CreateStandardDeck_NormalSuit_ContainsConsecutiveNumbers(CardSuit suit)
        {
            IReadOnlyList<Card> deck = DeckRuleSet.CreateStandardDeck();

            Assert.That(deck.Where(card => card.Suit == suit).Select(card => card.Number),
                Is.EqualTo(Enumerable.Range(MinimumNormalNumber, NormalCardsPerSuit)));
        }

        [Test]
        public void CreateStandardDeck_NormalCards_HaveNoSpecialSymbol()
        {
            IReadOnlyList<Card> deck = DeckRuleSet.CreateStandardDeck();

            Assert.That(deck.Where(card => card.Suit != CardSuit.Special).Select(card => card.SpecialSymbol),
                Is.All.EqualTo(SpecialCardSymbol.None));
        }

        [Test]
        public void CreateStandardDeck_Called_ContainsFourSpecialCards()
        {
            IReadOnlyList<Card> deck = DeckRuleSet.CreateStandardDeck();

            Assert.That(deck.Count(card => card.Suit == CardSuit.Special), Is.EqualTo(SpecialCardCount));
        }

        [Test]
        public void CreateStandardDeck_SpecialCards_HaveSpecialNumber()
        {
            IReadOnlyList<Card> deck = DeckRuleSet.CreateStandardDeck();

            Assert.That(deck.Where(card => card.Suit == CardSuit.Special).Select(card => card.Number),
                Is.All.EqualTo(SpecialCardNumber));
        }

        [Test]
        public void CreateStandardDeck_SpecialCards_FollowOfficialSymbolOrder()
        {
            IReadOnlyList<Card> deck = DeckRuleSet.CreateStandardDeck();

            Assert.That(deck.Where(card => card.Suit == CardSuit.Special).Select(card => card.SpecialSymbol),
                Is.EqualTo(OfficialSpecialSymbols));
        }

        [Test]
        public void CreateStandardDeck_CalledTwice_ReturnsIndependentCollections()
        {
            IReadOnlyList<Card> firstDeck = DeckRuleSet.CreateStandardDeck();

            IReadOnlyList<Card> secondDeck = DeckRuleSet.CreateStandardDeck();

            Assert.That(secondDeck, Is.Not.SameAs(firstDeck));
        }

        [TestCase(DiamondOneCardId, CardSuit.Diamond)]
        [TestCase(DiamondNineCardId, CardSuit.Diamond)]
        [TestCase(ClubOneCardId, CardSuit.Club)]
        [TestCase(HeartOneCardId, CardSuit.Heart)]
        [TestCase(SpadeOneCardId, CardSuit.Spade)]
        [TestCase(SpadeNineCardId, CardSuit.Spade)]
        [TestCase(SpecialSpadeCardId, CardSuit.Special)]
        [TestCase(SpecialHeartCardId, CardSuit.Special)]
        [TestCase(SpecialClubCardId, CardSuit.Special)]
        [TestCase(SpecialDiamondCardId, CardSuit.Special)]
        public void GetCardById_ValidCardId_ReturnsExpectedSuit(int cardId, CardSuit expectedSuit)
        {
            Card card = DeckRuleSet.GetCardById(cardId);

            Assert.That(card.Suit, Is.EqualTo(expectedSuit));
        }

        [TestCase(DiamondOneCardId, MinimumNormalNumber)]
        [TestCase(DiamondNineCardId, MaximumNormalNumber)]
        [TestCase(ClubOneCardId, MinimumNormalNumber)]
        [TestCase(HeartOneCardId, MinimumNormalNumber)]
        [TestCase(SpadeOneCardId, MinimumNormalNumber)]
        [TestCase(SpadeNineCardId, MaximumNormalNumber)]
        [TestCase(SpecialSpadeCardId, SpecialCardNumber)]
        [TestCase(SpecialHeartCardId, SpecialCardNumber)]
        [TestCase(SpecialClubCardId, SpecialCardNumber)]
        [TestCase(SpecialDiamondCardId, SpecialCardNumber)]
        public void GetCardById_ValidCardId_ReturnsExpectedNumber(int cardId, int expectedNumber)
        {
            Card card = DeckRuleSet.GetCardById(cardId);

            Assert.That(card.Number, Is.EqualTo(expectedNumber));
        }

        [TestCase(DiamondOneCardId, SpecialCardSymbol.None)]
        [TestCase(DiamondNineCardId, SpecialCardSymbol.None)]
        [TestCase(ClubOneCardId, SpecialCardSymbol.None)]
        [TestCase(HeartOneCardId, SpecialCardSymbol.None)]
        [TestCase(SpadeOneCardId, SpecialCardSymbol.None)]
        [TestCase(SpadeNineCardId, SpecialCardSymbol.None)]
        [TestCase(SpecialSpadeCardId, SpecialCardSymbol.Spade)]
        [TestCase(SpecialHeartCardId, SpecialCardSymbol.Heart)]
        [TestCase(SpecialClubCardId, SpecialCardSymbol.Club)]
        [TestCase(SpecialDiamondCardId, SpecialCardSymbol.Diamond)]
        public void GetCardById_ValidCardId_ReturnsExpectedSymbol(int cardId, SpecialCardSymbol expectedSymbol)
        {
            Card card = DeckRuleSet.GetCardById(cardId);

            Assert.That(card.SpecialSymbol, Is.EqualTo(expectedSymbol));
        }

        [TestCase(int.MinValue)]
        [TestCase(NegativeInvalidCardId)]
        [TestCase(ZeroInvalidCardId)]
        [TestCase(AboveMaximumCardId)]
        [TestCase(int.MaxValue)]
        public void GetCardById_OutOfRangeCardId_ThrowsArgumentOutOfRangeException(int invalidCardId)
        {
            Assert.That((TestDelegate)(() => DeckRuleSet.GetCardById(invalidCardId)),
                Throws.TypeOf<ArgumentOutOfRangeException>());
        }
    }
}
