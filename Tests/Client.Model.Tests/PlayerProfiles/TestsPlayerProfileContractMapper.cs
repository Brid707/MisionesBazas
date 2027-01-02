using System;
using Model.Services;
using NUnit.Framework;
using CardSkinChangeContract = Model.PlayerProfileService.CardSkinChange;
using CardSkinUnlockContract = Model.PlayerProfileService.CardSkinUnlock;
using EquippedCardSkinContract = Model.PlayerProfileService.EquippedCardSkin;
using PlayerLeaderboardEntryContract = Model.PlayerProfileService.PlayerLeaderboardEntry;
using PlayerProfileDetailsContract = Model.PlayerProfileService.PlayerProfileDetails;
using PlayerProfileFailureReasonContract = Model.PlayerProfileService.PlayerProfileFailureReason;
using ProfileBiographyUpdateContract = Model.PlayerProfileService.ProfileBiographyUpdate;
using PublicPlayerProfileDetailsContract = Model.PlayerProfileService.PublicPlayerProfileDetails;
using PublicPlayerProfileLookupContract = Model.PlayerProfileService.PublicPlayerProfileLookup;

namespace Client.Model.Tests.PlayerProfiles
{
    [TestFixture]
    public sealed class TestsPlayerProfileContractMapper
    {
        private const byte CardSkinId = 3;
        private const int ProfileOwnerUserId = 7;
        private const int GuestViewerUserId = -3;
        private const string Username = "captain_one";
        private const string Email = "captain@example.com";
        private const string Biography = "Explorer";
        private const string AccountSessionToken = "fixture-account-session";
        private const string GuestSessionToken = "fixture-guest-session";
        private const string LobbyCode = "ABC12";
        private const long TotalExperience = 1200;
        private const int Level = 4;
        private const int Position = 2;
        private const PlayerProfileFailureReasonContract UnknownFailureReason =
            (PlayerProfileFailureReasonContract)int.MaxValue;

        private static readonly DateTime CreatedAtUtc = new DateTime(2026, 1, 15, 0, 0, 0, DateTimeKind.Utc);

        [Test]
        public void MapToContract_ProfileLookup_PreservesData()
        {
            var lookup = new PublicPlayerProfileLookup
            {
                ProfileOwnerUserId = ProfileOwnerUserId,
                ProfileOwnerUsername = Username,
                AccountSessionToken = AccountSessionToken,
                GuestViewerUserId = GuestViewerUserId,
                GuestSessionToken = GuestSessionToken,
                LobbyCode = LobbyCode
            };

            PublicPlayerProfileLookupContract contract = PlayerProfileContractMapper.MapToContract(lookup);

            Assert.That(new object[] { contract.ProfileOwnerUserId, contract.ProfileOwnerUsername,
                contract.AccountSessionToken, contract.GuestViewerUserId, contract.GuestSessionToken,
                contract.LobbyCode }, Is.EqualTo(new object[] { ProfileOwnerUserId, Username, AccountSessionToken,
                GuestViewerUserId, GuestSessionToken, LobbyCode }));
        }

        [Test]
        public void MapToContract_BiographyUpdate_PreservesData()
        {
            var update = new ProfileBiographyUpdate
            {
                AccountSessionToken = AccountSessionToken,
                Biography = Biography
            };

            ProfileBiographyUpdateContract contract = PlayerProfileContractMapper.MapToContract(update);

            Assert.That(new[] { contract.AccountSessionToken, contract.Biography },
                Is.EqualTo(new[] { AccountSessionToken, Biography }));
        }

        [Test]
        public void MapPublicProfile_MissingProfile_ReturnsNull()
        {
            PublicPlayerProfileDetails profile = PlayerProfileContractMapper.MapPublicProfile(null);

            Assert.That(profile, Is.Null);
        }

        [Test]
        public void MapPublicProfile_LoadedProfile_PreservesData()
        {
            var contract = new PublicPlayerProfileDetailsContract
            {
                ProfileOwnerUserId = ProfileOwnerUserId,
                Username = Username,
                Biography = Biography,
                AccountCreatedAtUtc = CreatedAtUtc,
                TotalXp = TotalExperience,
                Level = Level
            };

            PublicPlayerProfileDetails profile = PlayerProfileContractMapper.MapPublicProfile(contract);

            Assert.That(new object[] { profile.ProfileOwnerUserId, profile.Username, profile.Biography,
                profile.AccountCreatedAtUtc, profile.TotalXp, profile.Level }, Is.EqualTo(new object[] {
                ProfileOwnerUserId, Username, Biography, CreatedAtUtc, TotalExperience, Level }));
        }

        [Test]
        public void MapOwnProfile_MissingProfile_ReturnsNull()
        {
            PlayerProfileDetails profile = PlayerProfileContractMapper.MapOwnProfile(null);

            Assert.That(profile, Is.Null);
        }

        [Test]
        public void MapOwnProfile_LoadedProfile_PreservesData()
        {
            var contract = new PlayerProfileDetailsContract
            {
                Username = Username,
                Email = Email,
                AccountCreatedAtUtc = CreatedAtUtc,
                Biography = Biography,
                TotalXp = TotalExperience,
                Level = Level
            };

            PlayerProfileDetails profile = PlayerProfileContractMapper.MapOwnProfile(contract);

            Assert.That(new object[] { profile.Username, profile.Email, profile.AccountCreatedAtUtc,
                profile.Biography, profile.TotalXp, profile.Level }, Is.EqualTo(new object[] { Username, Email,
                CreatedAtUtc, Biography, TotalExperience, Level }));
        }

        [Test]
        public void MapOwnProfile_CardSkins_PreservesEquippedSkinAndLevels()
        {
            var contract = new PlayerProfileDetailsContract
            {
                EquippedCardSkinId = CardSkinId,
                CardSkins = new[] { new CardSkinUnlockContract { CardSkinId = CardSkinId, RequiredLevel = Level } }
            };

            PlayerProfileDetails profile = PlayerProfileContractMapper.MapOwnProfile(contract);

            Assert.That(new object[] { profile.EquippedCardSkinId, profile.CardSkins[0].CardSkinId,
                profile.CardSkins[0].RequiredLevel }, Is.EqualTo(new object[] { CardSkinId, CardSkinId, Level }));
        }

        [Test]
        public void MapToContract_CardSkinChange_PreservesData()
        {
            CardSkinChangeContract contract = PlayerProfileContractMapper.MapToContract(new CardSkinChange
            {
                AccountSessionToken = Username,
                CardSkinId = CardSkinId
            });

            Assert.That(new object[] { contract.AccountSessionToken, contract.CardSkinId },
                Is.EqualTo(new object[] { Username, CardSkinId }));
        }

        [Test]
        public void MapEquippedCardSkins_RoomSkins_PreservesOwnerAndSkin()
        {
            var contract = new EquippedCardSkinContract
            {
                ProfileOwnerUserId = ProfileOwnerUserId,
                CardSkinId = CardSkinId
            };

            EquippedCardSkin equipped = PlayerProfileContractMapper.MapEquippedCardSkins(new[] { contract })[0];

            Assert.That(new object[] { equipped.ProfileOwnerUserId, equipped.CardSkinId },
                Is.EqualTo(new object[] { ProfileOwnerUserId, CardSkinId }));
        }

        [Test]
        public void MapLeaderboard_MissingEntries_ReturnsNull()
        {
            PlayerLeaderboardEntry[] entries = PlayerProfileContractMapper.MapLeaderboard(null);

            Assert.That(entries, Is.Null);
        }

        [Test]
        public void MapLeaderboard_EntriesWithMissingItem_KeepsOnlyRankedPlayer()
        {
            var contract = new PlayerLeaderboardEntryContract
            {
                ProfileOwnerUserId = ProfileOwnerUserId,
                Position = Position,
                Username = Username,
                TotalXP = TotalExperience,
                Level = Level
            };

            PlayerLeaderboardEntry[] entries = PlayerProfileContractMapper.MapLeaderboard(new[] { null, contract });

            Assert.That(entries, Has.One.Matches<PlayerLeaderboardEntry>(IsExpectedEntry));
        }

        [Test]
        public void MapFailureReason_EveryContractReason_PreservesReasonName(
            [Values] PlayerProfileFailureReasonContract failureReason)
        {
            string expectedName = failureReason.ToString();

            PlayerProfileFailureReason mappedReason = PlayerProfileContractMapper.MapFailureReason(failureReason);

            Assert.That(mappedReason.ToString(), Is.EqualTo(expectedName));
        }

        [Test]
        public void MapFailureReason_UnknownContractReason_ReportsUnavailableProfile()
        {
            PlayerProfileFailureReasonContract failureReason = UnknownFailureReason;

            PlayerProfileFailureReason mappedReason = PlayerProfileContractMapper.MapFailureReason(failureReason);

            Assert.That(mappedReason, Is.EqualTo(PlayerProfileFailureReason.ProfileUnavailable));
        }

        private static bool IsExpectedEntry(PlayerLeaderboardEntry entry)
        {
            return entry.ProfileOwnerUserId == ProfileOwnerUserId && entry.Position == Position &&
                entry.Username == Username && entry.TotalXP == TotalExperience && entry.Level == Level;
        }
    }
}
