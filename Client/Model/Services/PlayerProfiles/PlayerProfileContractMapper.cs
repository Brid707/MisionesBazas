using System.Collections.Generic;
using System.Linq;
using CardSkinChangeContract = Model.PlayerProfileService.CardSkinChange;
using CardSkinUnlockContract = Model.PlayerProfileService.CardSkinUnlock;
using EquippedCardSkinContract = Model.PlayerProfileService.EquippedCardSkin;
using PlayerLeaderboardEntryContract = Model.PlayerProfileService.PlayerLeaderboardEntry;
using PlayerProfileDetailsContract = Model.PlayerProfileService.PlayerProfileDetails;
using PlayerProfileFailureReasonContract = Model.PlayerProfileService.PlayerProfileFailureReason;
using ProfileBiographyUpdateContract = Model.PlayerProfileService.ProfileBiographyUpdate;
using PublicPlayerProfileDetailsContract = Model.PlayerProfileService.PublicPlayerProfileDetails;
using PublicPlayerProfileLookupContract = Model.PlayerProfileService.PublicPlayerProfileLookup;

namespace Model.Services
{
    /// <summary>Translates the player profile service contracts to client models and back.</summary>
    internal static class PlayerProfileContractMapper
    {
        private static readonly IReadOnlyDictionary<PlayerProfileFailureReasonContract, PlayerProfileFailureReason>
            FailureReasonsByContract = new Dictionary<PlayerProfileFailureReasonContract, PlayerProfileFailureReason>
            {
                { PlayerProfileFailureReasonContract.AccessDenied, PlayerProfileFailureReason.AccessDenied },
                { PlayerProfileFailureReasonContract.InvalidBiography, PlayerProfileFailureReason.InvalidBiography },
                {
                    PlayerProfileFailureReasonContract.ProfileUnavailable,
                    PlayerProfileFailureReason.ProfileUnavailable
                },
                { PlayerProfileFailureReasonContract.ProfileNotFound, PlayerProfileFailureReason.ProfileNotFound },
                { PlayerProfileFailureReasonContract.InvalidCardSkin, PlayerProfileFailureReason.InvalidCardSkin },
                { PlayerProfileFailureReasonContract.CardSkinLocked, PlayerProfileFailureReason.CardSkinLocked },
                { PlayerProfileFailureReasonContract.MatchInProgress, PlayerProfileFailureReason.MatchInProgress }
            };

        public static PublicPlayerProfileLookupContract MapToContract(PublicPlayerProfileLookup profileLookup)
        {
            return new PublicPlayerProfileLookupContract
            {
                ProfileOwnerUserId = profileLookup.ProfileOwnerUserId,
                ProfileOwnerUsername = profileLookup.ProfileOwnerUsername,
                AccountSessionToken = profileLookup.AccountSessionToken,
                GuestViewerUserId = profileLookup.GuestViewerUserId,
                GuestSessionToken = profileLookup.GuestSessionToken,
                LobbyCode = profileLookup.LobbyCode
            };
        }

        public static ProfileBiographyUpdateContract MapToContract(ProfileBiographyUpdate biographyUpdate)
        {
            return new ProfileBiographyUpdateContract
            {
                AccountSessionToken = biographyUpdate.AccountSessionToken,
                Biography = biographyUpdate.Biography
            };
        }

        public static CardSkinChangeContract MapToContract(CardSkinChange cardSkinChange)
        {
            return new CardSkinChangeContract
            {
                AccountSessionToken = cardSkinChange.AccountSessionToken,
                CardSkinId = cardSkinChange.CardSkinId
            };
        }

        public static EquippedCardSkin[] MapEquippedCardSkins(IEnumerable<EquippedCardSkinContract> equippedCardSkins)
        {
            return equippedCardSkins?.Where(equipped => equipped != null).Select(equipped => new EquippedCardSkin
            {
                ProfileOwnerUserId = equipped.ProfileOwnerUserId,
                CardSkinId = equipped.CardSkinId
            }).ToArray();
        }

        private static CardSkinUnlock[] MapCardSkins(IEnumerable<CardSkinUnlockContract> cardSkins)
        {
            return cardSkins?.Where(cardSkin => cardSkin != null).Select(cardSkin => new CardSkinUnlock
            {
                CardSkinId = cardSkin.CardSkinId,
                RequiredLevel = cardSkin.RequiredLevel
            }).ToArray();
        }

        public static PublicPlayerProfileDetails MapPublicProfile(PublicPlayerProfileDetailsContract profile)
        {
            PublicPlayerProfileDetails publicProfile = null;
            if (profile != null)
            {
                publicProfile = new PublicPlayerProfileDetails
                {
                    ProfileOwnerUserId = profile.ProfileOwnerUserId,
                    Username = profile.Username,
                    Biography = profile.Biography,
                    AccountCreatedAtUtc = profile.AccountCreatedAtUtc,
                    TotalXp = profile.TotalXp,
                    Level = profile.Level
                };
            }
            return publicProfile;
        }

        public static PlayerProfileDetails MapOwnProfile(PlayerProfileDetailsContract profile)
        {
            PlayerProfileDetails ownProfile = null;
            if (profile != null)
            {
                ownProfile = new PlayerProfileDetails
                {
                    Username = profile.Username,
                    Email = profile.Email,
                    AccountCreatedAtUtc = profile.AccountCreatedAtUtc,
                    Biography = profile.Biography,
                    TotalXp = profile.TotalXp,
                    Level = profile.Level,
                    EquippedCardSkinId = profile.EquippedCardSkinId,
                    CardSkins = MapCardSkins(profile.CardSkins)
                };
            }
            return ownProfile;
        }

        public static PlayerLeaderboardEntry[] MapLeaderboard(IEnumerable<PlayerLeaderboardEntryContract> entries)
        {
            return entries?.Where(entry => entry != null).Select(MapLeaderboardEntry).ToArray();
        }

        private static PlayerLeaderboardEntry MapLeaderboardEntry(PlayerLeaderboardEntryContract entry)
        {
            return new PlayerLeaderboardEntry
            {
                ProfileOwnerUserId = entry.ProfileOwnerUserId,
                Position = entry.Position,
                Username = entry.Username,
                TotalXP = entry.TotalXP,
                Level = entry.Level
            };
        }

        public static PlayerProfileFailureReason MapFailureReason(PlayerProfileFailureReasonContract failureReason)
        {
            return FailureReasonsByContract.TryGetValue(failureReason, out PlayerProfileFailureReason mappedReason)
                ? mappedReason
                : PlayerProfileFailureReason.ProfileUnavailable;
        }
    }
}
