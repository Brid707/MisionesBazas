using System;
using System.Collections.Generic;
using Application.Models;
using Application.Ports;
using TrickTakingMissions.Rules.Rules;

namespace Application.UseCases
{
    /// <summary>Coordinates own-profile persistence through the existing profile repository port.</summary>
    public sealed class PlayerProfileUseCase : IPlayerProfileUseCase
    {
        private const int DefaultLeaderboardLimit = 20;
        private const int MaximumLeaderboardLimit = 20;
        private const string InvalidBiographyMessage = "Biography exceeds the supported capacity.";
        private const string InvalidProfileSelectorMessage =
            "Select one account profile by identifier or exact username.";
        private readonly IPlayerProfileRepository _playerProfileRepository;
        private readonly IExperienceRepository _experienceRepository;

        public PlayerProfileUseCase(IPlayerProfileRepository playerProfileRepository)
        {
            _playerProfileRepository = playerProfileRepository;
        }

        public PlayerProfileUseCase(IPlayerProfileRepository playerProfileRepository,
            IExperienceRepository experienceRepository)
        {
            _playerProfileRepository = playerProfileRepository;
            _experienceRepository = experienceRepository;
        }

        public PublicPlayerProfile GetPublicProfile(int profileOwnerUserId, string profileOwnerUsername)
        {
            if (!PlayerProfileLookupPolicy.IsProfileLookupValid(profileOwnerUserId, profileOwnerUsername))
            {
                throw new ArgumentException(InvalidProfileSelectorMessage, nameof(profileOwnerUserId));
            }

            return _playerProfileRepository.GetPublicProfile(profileOwnerUserId, profileOwnerUsername);
        }

        public OwnPlayerProfile GetOwnProfile(int authenticatedAccountUserId)
        {
            return _playerProfileRepository.GetOwnProfile(authenticatedAccountUserId);
        }

        public string UpdateOwnBiography(int authenticatedAccountUserId, string biography)
        {
            if (!PlayerBiographyPolicy.IsBiographyValid(biography))
            {
                throw new ArgumentException(InvalidBiographyMessage, nameof(biography));
            }

            return _playerProfileRepository.UpdateBiography(authenticatedAccountUserId, biography);
        }

        public IReadOnlyList<PlayerLevelRankingEntry> GetExperienceLeaderboard(int maxEntries)
        {
            int boundedLimit = maxEntries > 0 && maxEntries <= MaximumLeaderboardLimit
                ? maxEntries
                : DefaultLeaderboardLimit;

            return _experienceRepository == null
                ? Array.Empty<PlayerLevelRankingEntry>()
                : _experienceRepository.GetPlayerLeaderboard(boundedLimit);
        }
    }
}
