using System;
using Application.Models;

namespace Application.Ports
{
    /// <summary>Defines the primary driving port for authenticated profile image updates and reads.</summary>
    public interface IProfileImageUseCase
    {
        PlayerProfileImageData ChangeOwnProfileImage(int authenticatedAccountUserId, byte[] imageBytes);

        PlayerProfileImageData[] GetPlayerProfileImages(int[] profileOwnerUserIds);

        byte[] GetProfileImage(Guid profileImageId);
    }
}
