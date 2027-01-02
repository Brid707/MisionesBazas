using System;
using System.Collections.Generic;
using System.Linq;
using System.ServiceModel;
using Application.Models;
using Application.Ports;
using Domain;
using Services.Contracts;
using Services.DataContracts;
using Services.Mapping;
using TrickTakingMissions.Rules.Rules;

namespace Services.Services
{
    /// <summary>Authorizes profile operations and translates persistence failures into declared WCF faults.</summary>
    [ServiceBehavior(InstanceContextMode = InstanceContextMode.Single, ConcurrencyMode = ConcurrencyMode.Multiple)]
    public sealed class PlayerProfileService : IPlayerProfileService
    {
        private const int UnspecifiedProfileOwnerUserId = 0;
        private const int MaximumProfileLobbyCodeLength = 16;
        private const int MaximumAccountSessionTokenLength = 256;
        private const string ProfileFaultMessage = "Profile operation could not be completed.";
        private readonly IPlayerProfileUseCase _playerProfileUseCase;
        private readonly ICardSkinUseCase _cardSkinUseCase;
        private readonly IAccountAccessPolicy _accountAccessPolicy;
        private readonly IGuestLobbyProfileAccess _guestLobbyProfileAccess;

        public PlayerProfileService(PlayerProfileServiceDependencyContext dependencies)
        {
            _playerProfileUseCase = dependencies.PlayerProfileUseCase;
            _cardSkinUseCase = dependencies.CardSkinUseCase;
            _accountAccessPolicy = dependencies.AccountAccessPolicy;
            _guestLobbyProfileAccess = dependencies.GuestLobbyProfileAccess;
        }

        public PlayerProfileDetails GetOwnProfile(string accountSessionToken)
        {
            return ExecuteProfileOperation(accountSessionToken, ReadOwnProfile);
        }

        public PublicPlayerProfileDetails GetPublicProfile(PublicPlayerProfileLookup profileLookup)
        {
            ValidatePublicLookup(profileLookup);
            return ExecuteProfileBoundary(() => ReadAuthorizedPublicProfile(profileLookup));
        }

        private PublicPlayerProfileDetails ReadAuthorizedPublicProfile(PublicPlayerProfileLookup profileLookup)
        {
            if (!string.IsNullOrEmpty(profileLookup.AccountSessionToken))
            {
                ResolveAccountUserId(profileLookup.AccountSessionToken);
            }
            else
            {
                EnsureGuestProfileAllowed(profileLookup);
            }
            PublicPlayerProfile profile = _playerProfileUseCase.GetPublicProfile(profileLookup.ProfileOwnerUserId,
                profileLookup.ProfileOwnerUsername);
            if (profile == null)
            {
                throw CreateFault(PlayerProfileFailureReason.ProfileNotFound);
            }
            return new PublicPlayerProfileDetails
            {
                ProfileOwnerUserId = profile.ProfileOwnerUserId,
                Username = profile.Username,
                Biography = profile.Biography,
                AccountCreatedAtUtc = profile.AccountCreatedAtUtc,
                TotalXp = profile.TotalXp,
                Level = profile.Level
            };
        }

        private static void ValidatePublicLookup(PublicPlayerProfileLookup profileLookup)
        {
            if (profileLookup == null || !PlayerProfileLookupPolicy.IsProfileLookupValid(
                profileLookup.ProfileOwnerUserId, profileLookup.ProfileOwnerUsername))
            {
                throw CreateFault(PlayerProfileFailureReason.ProfileNotFound);
            }
        }

        private void EnsureGuestProfileAllowed(PublicPlayerProfileLookup profileLookup)
        {
            bool hasGuestContext = profileLookup.ProfileOwnerUserId > UnspecifiedProfileOwnerUserId &&
                string.IsNullOrEmpty(profileLookup.ProfileOwnerUsername) &&
                !string.IsNullOrEmpty(profileLookup.GuestSessionToken) &&
                profileLookup.GuestSessionToken.Length <= MaximumAccountSessionTokenLength &&
                !string.IsNullOrWhiteSpace(profileLookup.LobbyCode) &&
                profileLookup.LobbyCode.Length <= MaximumProfileLobbyCodeLength;
            if (!hasGuestContext || !_guestLobbyProfileAccess.CanViewProfile(new GuestLobbyProfileAccessRequest
            {
                GuestSessionToken = profileLookup.GuestSessionToken,
                LobbyCode = profileLookup.LobbyCode,
                ProfileOwnerUserId = profileLookup.ProfileOwnerUserId
            }))
            {
                throw CreateFault(PlayerProfileFailureReason.AccessDenied);
            }
        }

        public string UpdateOwnBiography(ProfileBiographyUpdate biographyUpdate)
        {
            if (biographyUpdate == null || !PlayerBiographyPolicy.IsBiographyValid(biographyUpdate.Biography))
            {
                throw CreateFault(PlayerProfileFailureReason.InvalidBiography);
            }
            return ExecuteProfileOperation(biographyUpdate.AccountSessionToken,
                accountUserId => SaveOwnBiography(accountUserId, biographyUpdate.Biography));
        }

        public PlayerLeaderboardEntry[] GetExperienceLeaderboard(int maxEntries)
        {
            return ExecuteProfileBoundary(() => ReadExperienceLeaderboard(maxEntries));
        }

        private PlayerLeaderboardEntry[] ReadExperienceLeaderboard(int maxEntries)
        {
            IReadOnlyList<PlayerLevelRankingEntry> entries =
                _playerProfileUseCase.GetExperienceLeaderboard(maxEntries);
            return entries.Select((entry, index) => new PlayerLeaderboardEntry
            {
                ProfileOwnerUserId = entry.IdUser,
                Position = index + 1,
                Username = entry.Username,
                TotalXP = entry.TotalXp,
                Level = entry.Level,
                XpInLevel = entry.XpInLevel,
                RemainingXp = entry.RemainingXp
            }).ToArray();
        }

        public byte ChangeOwnCardSkin(CardSkinChange cardSkinChange)
        {
            if (cardSkinChange == null)
            {
                throw CreateFault(PlayerProfileFailureReason.InvalidCardSkin);
            }
            return ExecuteProfileOperation(cardSkinChange.AccountSessionToken,
                accountUserId => EquipCardSkin(accountUserId, cardSkinChange.CardSkinId));
        }

        private byte EquipCardSkin(int accountUserId, byte cardSkinId)
        {
            CardSkin? requestedCardSkin = CardSkinIdentifierMapper.FindByIdentifier(cardSkinId);
            CardSkinChangeStatus status = requestedCardSkin.HasValue
                ? _cardSkinUseCase.ChangeOwnCardSkin(accountUserId, requestedCardSkin.Value)
                : CardSkinChangeStatus.UnknownCardSkin;
            if (status != CardSkinChangeStatus.Changed)
            {
                throw CreateFault(CardSkinContractMapper.MapFailureReason(status));
            }
            return cardSkinId;
        }

        public EquippedCardSkin[] GetEquippedCardSkins(int[] participantUserIds)
        {
            if (participantUserIds == null || participantUserIds.Length > LobbyRoomRules.MaximumPlayerLimit)
            {
                throw CreateFault(PlayerProfileFailureReason.ProfileNotFound);
            }
            return ExecuteProfileBoundary(() => CardSkinContractMapper.MapEquippedCardSkins(
                _cardSkinUseCase.GetEquippedCardSkins(participantUserIds)));
        }

        private T ExecuteProfileOperation<T>(string accountSessionToken, Func<int, T> profileOperation)
        {
            return ExecuteProfileBoundary(() => profileOperation(ResolveAccountUserId(accountSessionToken)));
        }

        private static T ExecuteProfileBoundary<T>(Func<T> profileOperation)
        {
            T operationResult;
            try
            {
                operationResult = profileOperation();
            }
            catch (PlayerProfileUnavailableException)
            {
                throw CreateFault(PlayerProfileFailureReason.ProfileUnavailable);
            }
            catch (InvalidOperationException)
            {
                // Account-access persistence already records its database failure.
                throw CreateFault(PlayerProfileFailureReason.ProfileUnavailable);
            }
            return operationResult;
        }

        private PlayerProfileDetails ReadOwnProfile(int accountUserId)
        {
            OwnPlayerProfile ownProfile = _playerProfileUseCase.GetOwnProfile(accountUserId);
            if (ownProfile == null)
            {
                throw CreateFault(PlayerProfileFailureReason.ProfileNotFound);
            }
            return new PlayerProfileDetails
            {
                Username = ownProfile.Username,
                Email = ownProfile.Email,
                AccountCreatedAtUtc = ownProfile.AccountCreatedAtUtc,
                Biography = ownProfile.Biography,
                TotalXp = ownProfile.TotalXp,
                Level = ownProfile.Level,
                EquippedCardSkinId = CardSkinIdentifierMapper.MapToIdentifier(ownProfile.EquippedCardSkin),
                CardSkins = CardSkinContractMapper.MapUnlocks(CardSkinUnlockPolicy.RequiredLevels)
            };
        }

        private string SaveOwnBiography(int accountUserId, string biography)
        {
            string savedBiography = _playerProfileUseCase.UpdateOwnBiography(accountUserId, biography);
            if (savedBiography == null)
            {
                throw CreateFault(PlayerProfileFailureReason.ProfileNotFound);
            }
            return savedBiography;
        }

        private int ResolveAccountUserId(string accountSessionToken)
        {
            if (string.IsNullOrWhiteSpace(accountSessionToken) ||
                accountSessionToken.Length > MaximumAccountSessionTokenLength)
            {
                throw CreateFault(PlayerProfileFailureReason.AccessDenied);
            }
            int accountUserId = _accountAccessPolicy.ResolveAllowedAccountUserId(accountSessionToken);
            if (accountUserId <= 0)
            {
                throw CreateFault(PlayerProfileFailureReason.AccessDenied);
            }
            return accountUserId;
        }

        private static FaultException<PlayerProfileFault> CreateFault(PlayerProfileFailureReason failureReason)
        {
            return new FaultException<PlayerProfileFault>(new PlayerProfileFault { FailureReason = failureReason },
                new FaultReason(ProfileFaultMessage));
        }
    }
}
