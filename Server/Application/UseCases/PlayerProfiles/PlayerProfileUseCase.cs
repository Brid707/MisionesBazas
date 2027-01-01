using System;
using System.Collections.Generic;
using System.Linq;
using Application.Models;
using Application.Ports;
using TrickTakingMissions.Rules.Rules;

namespace Application.UseCases
{
    /// <summary>
    /// Coordinates profile and leaderboard persistence. While storage is unavailable, it returns the last own profile
    /// and leaderboard read; the profiles of other players are always read from storage.
    /// </summary>
    public sealed class PlayerProfileUseCase : IPlayerProfileUseCase
    {
        private const int DefaultLeaderboardLimit = 20;
        private const int MaximumLeaderboardLimit = 20;
        private const string InvalidBiographyMessage = "Biography exceeds the supported capacity.";
        private const string InvalidProfileSelectorMessage =
            "Select one account profile by identifier or exact username.";
        private readonly IPlayerProfileRepository _playerProfileRepository;
        private readonly IExperienceRepository _experienceRepository;
        private readonly LastKnownAccountDataRegistry _lastKnownAccountData;

        public PlayerProfileUseCase(IPlayerProfileRepository playerProfileRepository,
            IExperienceRepository experienceRepository, LastKnownAccountDataRegistry lastKnownAccountData)
        {
            _playerProfileRepository = playerProfileRepository;
            _experienceRepository = experienceRepository;
            _lastKnownAccountData = lastKnownAccountData;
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
            OwnPlayerProfile profile;
            long observedRevision = _lastKnownAccountData.OwnProfiles.ReadRevision();
            try
            {
                profile = _playerProfileRepository.GetOwnProfile(authenticatedAccountUserId);
                _lastKnownAccountData.OwnProfiles.Save(authenticatedAccountUserId, profile, observedRevision);
            }
            catch (PlayerProfileUnavailableException)
            {
                profile = _lastKnownAccountData.OwnProfiles.Find(authenticatedAccountUserId);
                if (profile == null)
                {
                    throw;
                }
            }

            return profile;
        }

        public string UpdateOwnBiography(int authenticatedAccountUserId, string biography)
        {
            if (!PlayerBiographyPolicy.IsBiographyValid(biography))
            {
                throw new ArgumentException(InvalidBiographyMessage, nameof(biography));
            }

            string savedBiography;
            try
            {
                savedBiography = _playerProfileRepository.UpdateBiography(authenticatedAccountUserId, biography);
            }
            finally
            {
                // A failed update may have been committed, so the previous profile cannot confirm its result.
                _lastKnownAccountData.OwnProfiles.Remove(authenticatedAccountUserId);
            }

            return savedBiography;
        }

        public IReadOnlyList<PlayerLevelRankingEntry> GetExperienceLeaderboard(int maxEntries)
        {
            int boundedLimit = maxEntries > 0 && maxEntries <= MaximumLeaderboardLimit
                ? maxEntries
                : DefaultLeaderboardLimit;

            IReadOnlyList<PlayerLevelRankingEntry> entries;
            long observedRevision = _lastKnownAccountData.Leaderboards.ReadRevision();
            try
            {
                entries = _experienceRepository.GetPlayerLeaderboard(boundedLimit);
                _lastKnownAccountData.Leaderboards.Save(boundedLimit, entries.ToArray(), observedRevision);
            }
            catch (InvalidOperationException)
            {
                entries = _lastKnownAccountData.Leaderboards.Find(boundedLimit);
                if (entries == null)
                {
                    throw;
                }
            }

            return entries;
        }
    }
}
