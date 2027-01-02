using System;
using Application.Models;
using Domain;

namespace Application.Ports
{
    /// <summary>
    /// Reads account profile data and replaces biography, card skin or profile image metadata.
    /// </summary>
    public interface IPlayerProfileRepository
    {
        PublicPlayerProfile GetPublicProfile(int profileOwnerUserId, string profileOwnerUsername);

        OwnPlayerProfile GetOwnProfile(int authenticatedAccountUserId);

        string UpdateBiography(int authenticatedAccountUserId, string biography);

        EquippedCardSkinData[] GetEquippedCardSkins(int[] profileOwnerUserIds);

        void UpdateEquippedCardSkin(int authenticatedAccountUserId, CardSkin cardSkin);

        PlayerProfileImageData[] GetProfileImages(int[] profileOwnerUserIds);

        Guid ReplaceProfileImage(int authenticatedAccountUserId, Guid profileImageId);
    }
}
