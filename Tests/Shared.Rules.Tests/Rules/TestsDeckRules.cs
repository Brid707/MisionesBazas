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

        [Test]
        public void CreateStandardDeck_Called_ReturnsFortyCards()
        {
            IReadOnlyList<Card> deck = DeckRules.CreateStandardDeck();

            Assert.That(deck.Count, Is.EqualTo(DeckRules.TotalDeckSize));
        }

        [Test]
        public void CreateStandardDeck_Called_AssignsConsecutiveCardIdsFromOneToForty()
        {
            IReadOnlyList<Card> deck = DeckRules.CreateStandardDeck();

            int[] cardIds = deck.Select(card => card.IdCard).ToArray();

            Assert.That(cardIds, Is.EqualTo(Enumerable.Range(DeckRules.MinimumCardId, DeckRules.TotalDeckSize)));
        }

        [Test]
        public void CreateStandardDeck_Called_ContainsThirtySixNormalCards()
        {
            IReadOnlyList<Card> deck = DeckRules.CreateStandardDeck();

            int normalCount = deck.Count(card => card.Suit != CardSuit.Special);

            Assert.That(normalCount, Is.EqualTo(NormalCardCount));
        }

        [TestCase(CardSuit.Diamond)]
        [TestCase(CardSuit.Club)]
        [TestCase(CardSuit.Heart)]
        [TestCase(CardSuit.Spade)]
        public void CreateStandardDeck_NormalSuit_ContainsNumbersOneThroughNine(CardSuit suit)
        {
            IReadOnlyList<Card> deck = DeckRules.CreateStandardDeck();

            int[] suitNumbers = deck.Where(card => card.Suit == suit).Select(card => card.Number).ToArray();

            Assert.That(suitNumbers, Is.EqualTo(Enumerable.Range(1, NormalCardsPerSuit)));
        }

        [Test]
        public void CreateStandardDeck_NormalCards_HaveNoSpecialSymbol()
        {
            IReadOnlyList<Card> deck = DeckRules.CreateStandardDeck();

            SpecialCardSymbol[] normalSymbols = deck
                .Where(card => card.Suit != CardSuit.Special)
                .Select(card => card.SpecialSymbol)
                .ToArray();

            Assert.That(normalSymbols, Is.All.EqualTo(SpecialCardSymbol.None));
        }

        [Test]
        public void CreateStandardDeck_Called_ContainsFourSpecialCards()
        {
            IReadOnlyList<Card> deck = DeckRules.CreateStandardDeck();

            int specialCount = deck.Count(card => card.Suit == CardSuit.Special);

            Assert.That(specialCount, Is.EqualTo(SpecialCardCount));
        }

        [Test]
        public void CreateStandardDeck_SpecialCards_UseZeroAsCardNumber()
        {
            IReadOnlyList<Card> deck = DeckRules.CreateStandardDeck();

            int[] specialNumbers = deck
                .Where(card => card.Suit == CardSuit.Special)
                .Select(card => card.Number)
                .ToArray();

            Assert.That(specialNumbers, Is.All.EqualTo(0));
        }

        [Test]
        public void CreateStandardDeck_SpecialCards_PreserveOfficialSymbolOrder()
        {
            IReadOnlyList<Card> deck = DeckRules.CreateStandardDeck();

            SpecialCardSymbol[] specialSymbols = deck
                .Where(card => card.Suit == CardSuit.Special)
                .Select(card => card.SpecialSymbol)
                .ToArray();

            Assert.That(specialSymbols, Is.EqualTo(new[]
            {
                SpecialCardSymbol.Spade,
                SpecialCardSymbol.Heart,
                SpecialCardSymbol.Club,
                SpecialCardSymbol.Diamond
            }));
        }

        [Test]
        public void CreateStandardDeck_CalledTwice_ReturnsIndependentCollections()
        {
            IReadOnlyList<Card> firstDeck = DeckRules.CreateStandardDeck();

            IReadOnlyList<Card> secondDeck = DeckRules.CreateStandardDeck();

            Assert.That(secondDeck, Is.Not.SameAs(firstDeck));
        }

        [TestCase(1, CardSuit.Diamond)]
        [TestCase(9, CardSuit.Diamond)]
        [TestCase(10, CardSuit.Club)]
        [TestCase(19, CardSuit.Heart)]
        [TestCase(28, CardSuit.Spade)]
        [TestCase(36, CardSuit.Spade)]
        [TestCase(37, CardSuit.Special)]
        [TestCase(40, CardSuit.Special)]
        public void GetCardById_ValidCardId_ReturnsExpectedSuit(int cardId, CardSuit expectedSuit)
        {
            Card card = DeckRules.GetCardById(cardId);

            Assert.That(card.Suit, Is.EqualTo(expectedSuit));
        }

        [TestCase(1, 1)]
        [TestCase(9, 9)]
        [TestCase(10, 1)]
        [TestCase(19, 1)]
        [TestCase(28, 1)]
        [TestCase(36, 9)]
        [TestCase(37, 0)]
        [TestCase(40, 0)]
        public void GetCardById_ValidCardId_ReturnsExpectedNumber(int cardId, int expectedNumber)
        {
            Card card = DeckRules.GetCardById(cardId);

            Assert.That(card.Number, Is.EqualTo(expectedNumber));
        }

        [TestCase(1, SpecialCardSymbol.None)]
        [TestCase(36, SpecialCardSymbol.None)]
        [TestCase(37, SpecialCardSymbol.Spade)]
        [TestCase(38, SpecialCardSymbol.Heart)]
        [TestCase(39, SpecialCardSymbol.Club)]
        [TestCase(40, SpecialCardSymbol.Diamond)]
        public void GetCardById_ValidCardId_ReturnsExpectedSpecialSymbol(
            int cardId,
            SpecialCardSymbol expectedSymbol)
        {
            Card card = DeckRules.GetCardById(cardId);

            Assert.That(card.SpecialSymbol, Is.EqualTo(expectedSymbol));
        }

        [TestCase(int.MinValue)]
        [TestCase(-1)]
        [TestCase(0)]
        [TestCase(41)]
        [TestCase(int.MaxValue)]
        public void GetCardById_OutOfRangeCardId_ThrowsArgumentOutOfRangeException(int invalidCardId)
        {
            Assert.That(
                (TestDelegate)(() => DeckRules.GetCardById(invalidCardId)),
                Throws.TypeOf<ArgumentOutOfRangeException>());
        }
    }
}
