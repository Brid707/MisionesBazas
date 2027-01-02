using System.Threading.Tasks;

namespace Model.Services
{
    /// <summary>Provides asynchronous profile and card skin operations without WPF dependencies.</summary>
    public interface IPlayerProfileClient
    {
        Task<PlayerProfileClientResult> GetPublicProfileAsync(PublicPlayerProfileLookup profileLookup);

        Task<PlayerProfileClientResult> GetOwnProfileAsync(string accountSessionToken);

        Task<PlayerProfileClientResult> UpdateOwnBiographyAsync(ProfileBiographyUpdate biographyUpdate);

        Task<PlayerProfileClientResult> GetExperienceLeaderboardAsync(int maxEntries);

        Task<PlayerProfileClientResult> ChangeOwnCardSkinAsync(CardSkinChange cardSkinChange);

        Task<PlayerProfileClientResult> GetEquippedCardSkinsAsync(int[] participantUserIds);
    }
}
