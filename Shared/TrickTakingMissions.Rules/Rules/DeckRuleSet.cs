using System;
using System.Collections.Generic;
using TrickTakingMissions.Rules.Enums;
using TrickTakingMissions.Rules.Models;

namespace TrickTakingMissions.Rules.Rules
{
    /// <summary>
    /// Builds the official 40-card deck and resolves cards by their identifier.
    /// </summary>
    public static class DeckRuleSet
    {
        public const int TotalDeckSize = 40;
        public const int MinimumCardId = FirstNormalCardId;
        private const int FirstNormalCardId = 1;
        private const int FirstSpecialCardId = 37;
        private const int MinimumNormalNumber = 1;
        private const int MaximumNormalNumber = 9;
        private const int SpecialCardNumber = 0;

        private static readonly CardSuit[] NormalSuits =
        {
            CardSuit.Diamond,
            CardSuit.Club,
            CardSuit.Heart,
            CardSuit.Spade
        };

        private static readonly SpecialCardSymbol[] SpecialSymbolsInCardIdOrder =
        {
            SpecialCardSymbol.Spade,
            SpecialCardSymbol.Heart,
            SpecialCardSymbol.Club,
            SpecialCardSymbol.Diamond
        };

        // Declared after the suit arrays because static initializers run in textual order.
        private static readonly IReadOnlyList<Card> StandardDeckCards = CreateStandardDeck();

        public static IReadOnlyList<Card> CreateStandardDeck()
        {
            var deckCards = new List<Card>(TotalDeckSize);
            AddNormalCards(deckCards);
            AddSpecialCards(deckCards);
            return deckCards.AsReadOnly();
        }

        public static Card GetCardById(int idCard)
        {
            if (idCard < FirstNormalCardId || idCard > TotalDeckSize)
            {
                throw new ArgumentOutOfRangeException(nameof(idCard));
            }

            return StandardDeckCards[idCard - FirstNormalCardId];
        }

        private static void AddNormalCards(List<Card> cards)
        {
            int nextCardId = FirstNormalCardId;
            foreach (CardSuit suit in NormalSuits)
            {
                for (int cardNumber = MinimumNormalNumber; cardNumber <= MaximumNormalNumber; cardNumber++)
                {
                    cards.Add(new Card
                    {
                        IdCard = nextCardId,
                        Suit = suit,
                        Number = cardNumber,
                        SpecialSymbol = SpecialCardSymbol.None
                    });
                    nextCardId++;
                }
            }
        }

        private static void AddSpecialCards(List<Card> cards)
        {
            int nextCardId = FirstSpecialCardId;
            foreach (SpecialCardSymbol specialSymbol in SpecialSymbolsInCardIdOrder)
            {
                cards.Add(new Card
                {
                    IdCard = nextCardId,
                    Suit = CardSuit.Special,
                    Number = SpecialCardNumber,
                    SpecialSymbol = specialSymbol
                });
                nextCardId++;
            }
        }
    }
}
