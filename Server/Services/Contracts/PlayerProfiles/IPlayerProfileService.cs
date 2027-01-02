using System.ServiceModel;
using Services.DataContracts;

namespace Services.Contracts
{
    /// <summary>Provides the caller's own profile and the public profile data of other players.</summary>
    [ServiceContract]
    public interface IPlayerProfileService
    {
        [OperationContract]
        [FaultContract(typeof(PlayerProfileFault))]
        PlayerProfileDetails GetOwnProfile(string accountSessionToken);

        [OperationContract]
        [FaultContract(typeof(PlayerProfileFault))]
        PublicPlayerProfileDetails GetPublicProfile(PublicPlayerProfileLookup profileLookup);

        [OperationContract]
        [FaultContract(typeof(PlayerProfileFault))]
        string UpdateOwnBiography(ProfileBiographyUpdate biographyUpdate);

        [OperationContract]
        [FaultContract(typeof(PlayerProfileFault))]
        PlayerLeaderboardEntry[] GetExperienceLeaderboard(int maxEntries);

        [OperationContract]
        [FaultContract(typeof(PlayerProfileFault))]
        byte ChangeOwnCardSkin(CardSkinChange cardSkinChange);

        [OperationContract]
        [FaultContract(typeof(PlayerProfileFault))]
        EquippedCardSkin[] GetEquippedCardSkins(int[] participantUserIds);
    }
}
