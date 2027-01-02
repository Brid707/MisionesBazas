using System;
using System.Collections.Generic;
using System.Globalization;
using TrickTakingMissions.Rules.Enums;
using TrickTakingMissions.Rules.Models;
using TrickTakingMissions.Rules.Rules;
using ViewModel.Constants;

namespace View.Converters
{
    internal static class CardArtworkPathResolver
    {
        private const string CardBackPath = "/View;component/Assets/Images/Cards/Skins/Backs/Card_Back_{0}.png";
        private const string CardFramePath =
            "/View;component/Assets/Images/Cards/Skins/Frames/Card_Frame_{0}_{1}.png";
        private const string CardSymbolPath =
            "/View;component/Assets/Images/Cards/Skins/Symbols/Card_{0}_{1}.png";
        private const string ObjectiveCardPath =
            "/View;component/Assets/Images/Cards/Card_Objective_{0}_{1}.png";
        private const string SpecialCardArtworkNumberName = "King";
        private const string AceFrameName = "Ace";
        private const string NumberFrameName = "Number";
        private const int AceNumber = 1;
        private static readonly IReadOnlyDictionary<int, string> NumberNames = new Dictionary<int, string>
        {
            { 1, "One" }, { 2, "Two" }, { 3, "Three" }, { 4, "Four" }, { 5, "Five" },
            { 6, "Six" }, { 7, "Seven" }, { 8, "Eight" }, { 9, "Nine" }
        };

        internal static IReadOnlyList<string> ResolveCardLayerPaths(int? cardId, CardSkin cardSkin)
        {
            Card card = FindCard(cardId);
            return card == null
                ? new[] { ResolveCardBackPath(cardSkin) }
                : new[] { ResolveCardFramePath(card, cardSkin), ResolveCardSymbolPath(card) };
        }

        internal static string ResolveObjectiveCardPath(int? cardId)
        {
            Card card = FindCard(cardId);
            return card == null || card.Suit == CardSuit.Special
                ? ResolveCardBackPath(CardSkin.Default)
                : FormatPath(ObjectiveCardPath, card.Suit, NumberNames[card.Number]);
        }

        internal static string ResolveCardBackPath(CardSkin cardSkin)
        {
            return FormatPath(CardBackPath, cardSkin);
        }

        private static Card FindCard(int? cardId)
        {
            Card card = null;
            if (cardId.HasValue)
            {
                try
                {
                    card = DeckRuleSet.GetCardById(cardId.Value);
                }
                catch (ArgumentOutOfRangeException)
                {
                    card = null;
                }
            }
            return card;
        }

        private static string ResolveCardFramePath(Card card, CardSkin cardSkin)
        {
            string frameName = NumberFrameName;
            if (card.Suit == CardSuit.Special)
            {
                frameName = SpecialCardArtworkNumberName;
            }
            else if (card.Number == AceNumber)
            {
                frameName = AceFrameName;
            }
            return FormatPath(CardFramePath, frameName, cardSkin);
        }

        private static string ResolveCardSymbolPath(Card card)
        {
            return card.Suit == CardSuit.Special
                ? FormatPath(CardSymbolPath, card.SpecialSymbol, SpecialCardArtworkNumberName)
                : FormatPath(CardSymbolPath, card.Suit, NumberNames[card.Number]);
        }

        private static string FormatPath(string pathFormat, params object[] nameParts)
        {
            return string.Format(CultureInfo.InvariantCulture, pathFormat, nameParts);
        }
    }
}
