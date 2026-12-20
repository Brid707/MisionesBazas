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

        [Test]
        public void CreateStandardDeck_Called_BuildsOfficialFortyCardDeck()
        {
            IReadOnlyList<Card> deck = DeckRuleSet.CreateStandardDeck();

            Assert.Multiple(() =>
            {
                Assert.That(deck.Count, Is.EqualTo(DeckRuleSet.TotalDeckSize));
                Assert.That(deck.Select(card => card.IdCard).ToArray(),
                    Is.EqualTo(Enumerable.Range(DeckRuleSet.MinimumCardId, DeckRuleSet.TotalDeckSize)));
                Assert.That(deck.Count(card => card.Suit != CardSuit.Special), Is.EqualTo(NormalCardCount));
                foreach (CardSuit suit in new[] { CardSuit.Diamond, CardSuit.Club, CardSuit.Heart, CardSuit.Spade })
                {
                    Assert.That(deck.Where(card => card.Suit == suit).Select(card => card.Number).ToArray(),
                        Is.EqualTo(Enumerable.Range(MinimumNormalNumber, NormalCardsPerSuit)));
                }
                Assert.That(deck.Where(card => card.Suit != CardSuit.Special)
                    .Select(card => card.SpecialSymbol).ToArray(), Is.All.EqualTo(SpecialCardSymbol.None));
                Assert.That(deck.Count(card => card.Suit == CardSuit.Special), Is.EqualTo(SpecialCardCount));
                Assert.That(deck.Where(card => card.Suit == CardSuit.Special)
                    .Select(card => card.Number).ToArray(), Is.All.EqualTo(SpecialCardNumber));
                Assert.That(deck.Where(card => card.Suit == CardSuit.Special)
                    .Select(card => card.SpecialSymbol).ToArray(), Is.EqualTo(new[]
                {
                    SpecialCardSymbol.Spade,
                    SpecialCardSymbol.Heart,
                    SpecialCardSymbol.Club,
                    SpecialCardSymbol.Diamond
                }));
            });
        }

        [Test]
        public void CreateStandardDeck_CalledTwice_ReturnsIndependentCollections()
        {
            IReadOnlyList<Card> firstDeck = DeckRuleSet.CreateStandardDeck();

            IReadOnlyList<Card> secondDeck = DeckRuleSet.CreateStandardDeck();

            Assert.That(secondDeck, Is.Not.SameAs(firstDeck));
        }

        [TestCase(DiamondOneCardId, CardSuit.Diamond, MinimumNormalNumber, SpecialCardSymbol.None)]
        [TestCase(DiamondNineCardId, CardSuit.Diamond, MaximumNormalNumber, SpecialCardSymbol.None)]
        [TestCase(ClubOneCardId, CardSuit.Club, MinimumNormalNumber, SpecialCardSymbol.None)]
        [TestCase(HeartOneCardId, CardSuit.Heart, MinimumNormalNumber, SpecialCardSymbol.None)]
        [TestCase(SpadeOneCardId, CardSuit.Spade, MinimumNormalNumber, SpecialCardSymbol.None)]
        [TestCase(SpadeNineCardId, CardSuit.Spade, MaximumNormalNumber, SpecialCardSymbol.None)]
        [TestCase(SpecialSpadeCardId, CardSuit.Special, SpecialCardNumber, SpecialCardSymbol.Spade)]
        [TestCase(SpecialHeartCardId, CardSuit.Special, SpecialCardNumber, SpecialCardSymbol.Heart)]
        [TestCase(SpecialClubCardId, CardSuit.Special, SpecialCardNumber, SpecialCardSymbol.Club)]
        [TestCase(SpecialDiamondCardId, CardSuit.Special, SpecialCardNumber, SpecialCardSymbol.Diamond)]
        public void GetCardById_ValidCardId_ReturnsExpectedProperties(int cardId, CardSuit expectedSuit,
            int expectedNumber, SpecialCardSymbol expectedSymbol)
        {
            Card card = DeckRuleSet.GetCardById(cardId);

            Assert.Multiple(() =>
            {
                Assert.That(card.Suit, Is.EqualTo(expectedSuit));
                Assert.That(card.Number, Is.EqualTo(expectedNumber));
                Assert.That(card.SpecialSymbol, Is.EqualTo(expectedSymbol));
            });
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
