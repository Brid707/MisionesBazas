using System;
using System.Collections.Generic;
using System.Linq;

namespace ViewModel.Constants
{
    /// <summary>Translates server card skin identifiers to the artwork available in this client.</summary>
    internal static class CardSkinMapper
    {
        private const byte DefaultIdentifier = 0;
        private const byte BronzeIdentifier = 1;
        private const byte SilverIdentifier = 2;
        private const byte GoldIdentifier = 3;
        private const byte DiamondIdentifier = 4;

        private static readonly Dictionary<CardSkin, byte> IdentifiersBySkin = new Dictionary<CardSkin, byte>
        {
            { CardSkin.Default, DefaultIdentifier },
            { CardSkin.Bronze, BronzeIdentifier },
            { CardSkin.Silver, SilverIdentifier },
            { CardSkin.Gold, GoldIdentifier },
            { CardSkin.Diamond, DiamondIdentifier }
        };

        private static readonly Dictionary<byte, CardSkin> SkinsByIdentifier =
            IdentifiersBySkin.ToDictionary(identifier => identifier.Value, identifier => identifier.Key);

        public static CardSkin MapFromIdentifier(byte cardSkinId)
        {
            return SkinsByIdentifier.TryGetValue(cardSkinId, out CardSkin cardSkin) ? cardSkin : CardSkin.Default;
        }

        public static byte MapToIdentifier(CardSkin cardSkin)
        {
            if (!IdentifiersBySkin.TryGetValue(cardSkin, out byte cardSkinId))
            {
                throw new ArgumentOutOfRangeException(nameof(cardSkin));
            }

            return cardSkinId;
        }
    }
}
