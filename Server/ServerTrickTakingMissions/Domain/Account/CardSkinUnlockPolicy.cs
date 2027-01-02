using System.Collections.Generic;

namespace Domain
{
    /// <summary>Defines the level that each card skin requires.</summary>
    public static class CardSkinUnlockPolicy
    {
        private const int DefaultRequiredLevel = 1;
        private const int BronzeRequiredLevel = 2;
        private const int SilverRequiredLevel = 4;
        private const int GoldRequiredLevel = 6;
        private const int DiamondRequiredLevel = 9;

        public static IReadOnlyDictionary<CardSkin, int> RequiredLevels { get; } = new Dictionary<CardSkin, int>
        {
            { CardSkin.Default, DefaultRequiredLevel },
            { CardSkin.Bronze, BronzeRequiredLevel },
            { CardSkin.Silver, SilverRequiredLevel },
            { CardSkin.Gold, GoldRequiredLevel },
            { CardSkin.Diamond, DiamondRequiredLevel }
        };

        public static bool IsKnown(CardSkin cardSkin)
        {
            return RequiredLevels.ContainsKey(cardSkin);
        }

        public static bool IsUnlocked(CardSkin cardSkin, int level)
        {
            return RequiredLevels.TryGetValue(cardSkin, out int requiredLevel) && level >= requiredLevel;
        }

        public static CardSkin ResolveStoredSkin(byte storedCardSkinId)
        {
            return CardSkinIdentifierMapper.FindByIdentifier(storedCardSkinId) ?? CardSkin.Default;
        }
    }
}
