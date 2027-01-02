using Application.Models;
using Domain;

namespace Application.Ports
{
    /// <summary>Changes the card skin of an authorized account and reads the skins of a room.</summary>
    public interface ICardSkinUseCase
    {
        CardSkinChangeStatus ChangeOwnCardSkin(int authenticatedAccountUserId, CardSkin cardSkin);

        EquippedCardSkinData[] GetEquippedCardSkins(int[] participantUserIds);
    }
}
