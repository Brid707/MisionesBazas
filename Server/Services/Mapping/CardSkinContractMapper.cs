using System.Collections.Generic;
using System.Linq;
using Application.Models;
using Domain;
using Services.DataContracts;

namespace Services.Mapping
{
    internal static class CardSkinContractMapper
    {
        private static readonly IReadOnlyDictionary<CardSkinChangeStatus, PlayerProfileFailureReason>
            FailureReasonsByStatus = new Dictionary<CardSkinChangeStatus, PlayerProfileFailureReason>
            {
                { CardSkinChangeStatus.UnknownCardSkin, PlayerProfileFailureReason.InvalidCardSkin },
                { CardSkinChangeStatus.LevelRequired, PlayerProfileFailureReason.CardSkinLocked },
                { CardSkinChangeStatus.MatchInProgress, PlayerProfileFailureReason.MatchInProgress },
                { CardSkinChangeStatus.AccountNotFound, PlayerProfileFailureReason.ProfileNotFound }
            };

        internal static PlayerProfileFailureReason MapFailureReason(CardSkinChangeStatus status)
        {
            return ContractEnumMapper.MapEnum(status, FailureReasonsByStatus);
        }

        internal static EquippedCardSkin[] MapEquippedCardSkins(IEnumerable<EquippedCardSkinData> equippedCardSkins)
        {
            return equippedCardSkins.Select(MapEquippedCardSkin).ToArray();
        }

        internal static CardSkinUnlock[] MapUnlocks(IEnumerable<KeyValuePair<CardSkin, int>> requiredLevels)
        {
            return requiredLevels.Select(MapUnlock).ToArray();
        }

        private static EquippedCardSkin MapEquippedCardSkin(EquippedCardSkinData equippedCardSkin)
        {
            return new EquippedCardSkin
            {
                ProfileOwnerUserId = equippedCardSkin.ProfileOwnerUserId,
                CardSkinId = CardSkinIdentifierMapper.MapToIdentifier(equippedCardSkin.CardSkin)
            };
        }

        private static CardSkinUnlock MapUnlock(KeyValuePair<CardSkin, int> requirement)
        {
            return new CardSkinUnlock
            {
                CardSkinId = CardSkinIdentifierMapper.MapToIdentifier(requirement.Key),
                RequiredLevel = requirement.Value
            };
        }
    }
}
