using System.Linq;
using Model.Services;

namespace TestSupport
{
    /// <summary>Creates own-profile responses with the card skin levels published by the server.</summary>
    internal static class CardSkinProfileFactory
    {
        private static readonly int[] RequiredLevelsByIdentifier = { 1, 2, 4, 6, 9 };

        internal static PlayerProfileClientResult CreateResult(int? level, byte equippedCardSkinId)
        {
            return new PlayerProfileClientResult
            {
                Profile = new PlayerProfileDetails
                {
                    Level = level,
                    EquippedCardSkinId = equippedCardSkinId,
                    CardSkins = RequiredLevelsByIdentifier.Select(CreateUnlock).ToArray()
                }
            };
        }

        private static CardSkinUnlock CreateUnlock(int requiredLevel, int cardSkinId)
        {
            return new CardSkinUnlock { CardSkinId = (byte)cardSkinId, RequiredLevel = requiredLevel };
        }
    }
}
