using System;
using System.Collections.Generic;
using System.Linq;

namespace Domain
{
    /// <summary>Translates card skins to the identifiers used by storage and service contracts.</summary>
    public static class CardSkinIdentifierMapper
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

        public static byte MapToIdentifier(CardSkin cardSkin)
        {
            if (!IdentifiersBySkin.TryGetValue(cardSkin, out byte cardSkinId))
            {
                throw new ArgumentOutOfRangeException(nameof(cardSkin));
            }

            return cardSkinId;
        }

        public static CardSkin? FindByIdentifier(byte cardSkinId)
        {
            return SkinsByIdentifier.TryGetValue(cardSkinId, out CardSkin cardSkin) ? cardSkin : (CardSkin?)null;
        }
    }
}
