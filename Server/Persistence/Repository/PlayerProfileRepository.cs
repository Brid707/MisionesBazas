using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Data.Entity.Core;
using System.Data.Entity.Infrastructure;
using System.Linq;
using Application.Models;
using Application.Ports;
using Persistence.Entities;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Persistence.Repository
{
    /// <summary>
    /// Persists account profile fields and generated profile image references.
    /// </summary>
    public sealed class PlayerProfileRepository : IPlayerProfileRepository, IActiveProfileImageLookup
    {
        private const byte ActiveAccountStatus = 1;
        private const string ProfileImageFilePrefix = "Avatar_Profile_";
        private const string ProfileImageFileExtension = ".png";
        private const string GuidFormatN = "N";

        private const string ReadProfileMetadataEntityFailureTemplate =
            "Entity Framework connection failed while reading profile image metadata for {UserCount} user(s).";
        private const string ProfileOwnerNotFoundWarningTemplate =
            "Cannot replace profile image because authenticated user {UserId} does not exist.";
        private const string SaveProfileMetadataEntityFailureTemplate =
            "Entity Framework connection failed while saving profile image metadata for user {UserId}.";
        private const string SaveProfileMetadataDbUpdateFailureTemplate =
            "Database update failed while saving profile image metadata for user {UserId}.";

        private const string ReadProfileMetadataFailureMessage = "Profile image metadata could not be read.";
        private const string ProfileOwnerNotFoundMessage = "The profile owner does not exist.";
        private const string SaveProfileMetadataFailureMessage = "Profile image metadata could not be saved.";

        private readonly Func<TrickTakingMissionsBDEntities> _createContext;
        private readonly ILoggerService _logger;

        public PlayerProfileRepository(ILoggerService logger,
            Func<TrickTakingMissionsBDEntities> createContext = null)
        {
            _logger = logger;
            _createContext = createContext ?? (() => new TrickTakingMissionsBDEntities());
        }

        public PublicPlayerProfile GetPublicProfile(int profileOwnerUserId, string profileOwnerUsername)
        {
            return PlayerProfileDatabaseAccess.Execute(context => ReadPublicProfile(context, profileOwnerUserId,
                profileOwnerUsername), _logger, _createContext);
        }

        private static PublicPlayerProfile ReadPublicProfile(TrickTakingMissionsBDEntities context,
            int profileOwnerUserId, string profileOwnerUsername)
        {
            IQueryable<User> accounts = context.User.AsNoTracking().Where(account =>
                account.Status == ActiveAccountStatus);
            accounts = profileOwnerUserId > 0
                ? accounts.Where(account => account.IdUser == profileOwnerUserId)
                : accounts.Where(account => account.Username == profileOwnerUsername);
            PublicPlayerProfile profile = accounts.Select(account => new PublicPlayerProfile
            {
                ProfileOwnerUserId = account.IdUser,
                Username = account.Username,
                AccountCreatedAtUtc = account.CreatedAt,
                Biography = account.PlayerProfile == null ? string.Empty : account.PlayerProfile.Biography,
                TotalXp = account.Experience == null ? 0L : account.Experience.TotalXP
            }).SingleOrDefault();
            if (profile != null)
            {
                profile.AccountCreatedAtUtc = DateTime.SpecifyKind(profile.AccountCreatedAtUtc, DateTimeKind.Utc);
                profile.Biography = profile.Biography ?? string.Empty;
                long totalXp = profile.TotalXp ?? 0L;
                profile.TotalXp = totalXp;
                profile.Level = Domain.MissionExperiencePolicy.CalculateLevelProgress(totalXp).Level;
            }
            return profile;
        }

        public OwnPlayerProfile GetOwnProfile(int authenticatedAccountUserId)
        {
            return PlayerProfileDatabaseAccess.Execute(context => ReadOwnProfile(context, authenticatedAccountUserId),
                _logger);
        }

        public string UpdateBiography(int authenticatedAccountUserId, string biography)
        {
            return PlayerProfileDatabaseAccess.Execute(context =>
            {
                string savedBiography;
                using (DbContextTransaction transaction = context.Database.BeginTransaction(
                    System.Data.IsolationLevel.Serializable))
                {
                    savedBiography = SaveBiography(context, authenticatedAccountUserId, biography);
                    transaction.Commit();
                }

                return savedBiography;
            }, _logger, _createContext);
        }

        private static OwnPlayerProfile ReadOwnProfile(TrickTakingMissionsBDEntities context, int accountUserId)
        {
            OwnPlayerProfile profile = context.User.AsNoTracking()
                .Where(account => account.IdUser == accountUserId && account.Status == ActiveAccountStatus)
                .Select(account => new OwnPlayerProfile
                {
                    Username = account.Username,
                    Email = account.Email,
                    AccountCreatedAtUtc = account.CreatedAt,
                    Biography = account.PlayerProfile == null ? string.Empty : account.PlayerProfile.Biography,
                    TotalXp = account.Experience == null ? 0L : account.Experience.TotalXP
                }).SingleOrDefault();
            if (profile != null)
            {
                profile.AccountCreatedAtUtc = DateTime.SpecifyKind(profile.AccountCreatedAtUtc, DateTimeKind.Utc);
                profile.Biography = profile.Biography ?? string.Empty;
                long totalXp = profile.TotalXp ?? 0L;
                profile.TotalXp = totalXp;
                profile.Level = Domain.MissionExperiencePolicy.CalculateLevelProgress(totalXp).Level;
            }
            return profile;
        }

        private static string SaveBiography(TrickTakingMissionsBDEntities context, int accountUserId,
            string biography)
        {
            EnsureActiveAccountForUpdate(context, accountUserId);
            PlayerProfile profile = context.PlayerProfile.Find(accountUserId);
            if (profile == null)
            {
                User account = context.User.Find(accountUserId);
                if (account != null)
                {
                    profile = new PlayerProfile
                    {
                        IdUser = accountUserId,
                        DisplayName = account.Username,
                        CreatedAt = DateTime.UtcNow
                    };
                    context.PlayerProfile.Add(profile);
                }
            }
            string savedBiography = null;
            if (profile != null)
            {
                profile.Biography = biography;
                profile.UpdatedAt = DateTime.UtcNow;
                context.SaveChanges();
                savedBiography = profile.Biography;
            }
            return savedBiography;
        }

        public PlayerProfileImageData[] GetProfileImages(int[] profileOwnerUserIds)
        {
            PlayerProfileImageData[] profileImages;
            try
            {
                using (var context = new TrickTakingMissionsBDEntities())
                {
                    List<StoredProfileImageReference> storedProfiles = context.PlayerProfile.AsNoTracking()
                        .Where(profile => profileOwnerUserIds.Contains(profile.IdUser) &&
                            profile.User.Status == ActiveAccountStatus)
                        .Select(profile => new StoredProfileImageReference
                        {
                            IdUser = profile.IdUser,
                            AvatarPath = profile.AvatarPath
                        }).ToList();
                    profileImages = profileOwnerUserIds.Select(ownerId => new PlayerProfileImageData
                    {
                        ProfileOwnerUserId = ownerId,
                        ProfileImageId = ParseProfileImageId(storedProfiles
                            .FirstOrDefault(profile => profile.IdUser == ownerId)?.AvatarPath)
                    }).ToArray();
                }
            }
            catch (EntityException ex)
            {
                _logger.Error(ex, ReadProfileMetadataEntityFailureTemplate,
                    profileOwnerUserIds != null ? profileOwnerUserIds.Length : 0);
                throw new InvalidOperationException(ReadProfileMetadataFailureMessage, ex);
            }
            return profileImages;
        }

        public Guid ReplaceProfileImage(int authenticatedAccountUserId, Guid profileImageId)
        {
            Guid previousImageId;
            try
            {
                using (var context = new TrickTakingMissionsBDEntities())
                {
                    using (DbContextTransaction transaction = context.Database.BeginTransaction(
                        System.Data.IsolationLevel.Serializable))
                    {
                        PlayerProfile profile = GetOrCreateProfile(context, authenticatedAccountUserId);
                        previousImageId = ParseProfileImageId(profile.AvatarPath);
                        profile.AvatarPath = ProfileImageFilePrefix + profileImageId.ToString(GuidFormatN) +
                            ProfileImageFileExtension;
                        profile.UpdatedAt = DateTime.UtcNow;
                        context.SaveChanges();
                        transaction.Commit();
                    }
                }
            }
            catch (EntityException ex)
            {
                _logger.Error(ex, SaveProfileMetadataEntityFailureTemplate, authenticatedAccountUserId);
                throw new InvalidOperationException(SaveProfileMetadataFailureMessage, ex);
            }
            catch (DbUpdateException ex)
            {
                _logger.Error(ex, SaveProfileMetadataDbUpdateFailureTemplate, authenticatedAccountUserId);
                throw new InvalidOperationException(SaveProfileMetadataFailureMessage, ex);
            }
            return previousImageId;
        }

        private PlayerProfile GetOrCreateProfile(TrickTakingMissionsBDEntities context,
            int authenticatedAccountUserId)
        {
            EnsureActiveAccountForUpdate(context, authenticatedAccountUserId);
            PlayerProfile profile = context.PlayerProfile.Find(authenticatedAccountUserId);
            if (profile == null)
            {
                User account = context.User.Find(authenticatedAccountUserId);
                if (account == null)
                {
                    _logger.Warning(ProfileOwnerNotFoundWarningTemplate, authenticatedAccountUserId);
                    throw new InvalidOperationException(ProfileOwnerNotFoundMessage);
                }
                profile = new PlayerProfile
                {
                    IdUser = authenticatedAccountUserId,
                    DisplayName = account.Username,
                    CreatedAt = DateTime.UtcNow
                };
                context.PlayerProfile.Add(profile);
            }
            return profile;
        }

        internal static Guid ParseProfileImageId(string storedImageName)
        {
            Guid profileImageId = Guid.Empty;
            bool hasExpectedShape = storedImageName != null &&
                storedImageName.StartsWith(ProfileImageFilePrefix, StringComparison.Ordinal) &&
                storedImageName.EndsWith(ProfileImageFileExtension, StringComparison.Ordinal);
            if (hasExpectedShape)
            {
                string imageIdentifier = storedImageName.Substring(ProfileImageFilePrefix.Length,
                    storedImageName.Length - ProfileImageFilePrefix.Length - ProfileImageFileExtension.Length);
                Guid.TryParseExact(imageIdentifier, GuidFormatN, out profileImageId);
            }
            return profileImageId;
        }
        public bool IsProfileImageAvailable(Guid profileImageId)
        {
            string imagePath = ProfileImageFilePrefix + profileImageId.ToString(GuidFormatN) +
                ProfileImageFileExtension;
            return PlayerProfileDatabaseAccess.Execute(context => context.PlayerProfile.Any(profile =>
                profile.User.Status == ActiveAccountStatus && profile.AvatarPath == imagePath),
                _logger, _createContext);
        }

        private static void EnsureActiveAccountForUpdate(TrickTakingMissionsBDEntities context, int accountUserId)
        {
            int activeAccounts = context.Database.SqlQuery<int>(
                "SELECT COUNT(*) FROM dbo.[User] WITH (UPDLOCK,HOLDLOCK) " +
                "WHERE IdUser=@AccountUserId AND Status=@ActiveStatus",
                new System.Data.SqlClient.SqlParameter("@AccountUserId", accountUserId),
                new System.Data.SqlClient.SqlParameter("@ActiveStatus", ActiveAccountStatus)).Single();
            if (activeAccounts != 1)
            {
                throw new InvalidOperationException(ProfileOwnerNotFoundMessage);
            }
        }

        private sealed class StoredProfileImageReference
        {
            public int IdUser { get; set; }
            public string AvatarPath { get; set; }
        }
    }
}
