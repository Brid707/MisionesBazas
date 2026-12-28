using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Data.SqlClient;
using System.Linq;
using Application.Models;
using Application.Ports;
using Domain;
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
        private const string ProfileOwnerNotFoundWarningTemplate =
            "Cannot replace profile image because authenticated user {UserId} does not exist.";
        private const string ProfileOwnerNotFoundMessage = "The profile owner does not exist.";

        private readonly Func<TrickTakingMissionsBDEntities> _createContext;
        private readonly ILoggerService _logger;

        public PlayerProfileRepository(ILoggerService logger, Func<TrickTakingMissionsBDEntities> createContext = null)
        {
            _logger = logger;
            _createContext = createContext ?? (() => new TrickTakingMissionsBDEntities());
        }

        public PublicPlayerProfile GetPublicProfile(int profileOwnerUserId, string profileOwnerUsername)
        {
            return PlayerProfileDatabaseAccess.Execute(context => ReadPublicProfile(context, profileOwnerUserId,
                profileOwnerUsername), _logger, _createContext);
        }

        public OwnPlayerProfile GetOwnProfile(int authenticatedAccountUserId)
        {
            return PlayerProfileDatabaseAccess.Execute(context => ReadOwnProfile(context, authenticatedAccountUserId),
                _logger, _createContext);
        }

        public string UpdateBiography(int authenticatedAccountUserId, string biography)
        {
            return PlayerProfileDatabaseAccess.Execute(context => SaveBiographyInTransaction(context,
                authenticatedAccountUserId, biography), _logger, _createContext);
        }

        public PlayerProfileImageData[] GetProfileImages(int[] profileOwnerUserIds)
        {
            return PlayerProfileDatabaseAccess.Execute(context => ReadProfileImages(context, profileOwnerUserIds),
                _logger, _createContext);
        }

        public Guid ReplaceProfileImage(int authenticatedAccountUserId, Guid profileImageId)
        {
            return PlayerProfileDatabaseAccess.Execute(context => ReplaceProfileImageInTransaction(context,
                authenticatedAccountUserId, profileImageId), _logger, _createContext);
        }

        public bool IsProfileImageAvailable(Guid profileImageId)
        {
            string imagePath = BuildProfileImagePath(profileImageId);
            return PlayerProfileDatabaseAccess.Execute(context => context.PlayerProfile.Any(profile =>
                profile.User.Status == ActiveAccountStatus && profile.AvatarPath == imagePath),
                _logger, _createContext);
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

        private static PublicPlayerProfile ReadPublicProfile(TrickTakingMissionsBDEntities context,
            int profileOwnerUserId, string profileOwnerUsername)
        {
            IQueryable<User> accounts = context.User.AsNoTracking().Where(account =>
                account.Status == ActiveAccountStatus);
            accounts = profileOwnerUserId > 0
                ? accounts.Where(account => account.IdUser == profileOwnerUserId)
                : accounts.Where(account => account.Username == profileOwnerUsername);
            PlayerProfileRow row = ReadNormalizedProfileRow(accounts);
            return row == null
                ? null
                : new PublicPlayerProfile
                {
                    ProfileOwnerUserId = row.IdUser,
                    Username = row.Username,
                    AccountCreatedAtUtc = row.AccountCreatedAtUtc,
                    Biography = row.Biography,
                    TotalXp = row.TotalXp,
                    Level = row.Level
                };
        }

        private static OwnPlayerProfile ReadOwnProfile(TrickTakingMissionsBDEntities context, int accountUserId)
        {
            IQueryable<User> matchingAccounts = context.User.AsNoTracking()
                .Where(account => account.IdUser == accountUserId && account.Status == ActiveAccountStatus);
            PlayerProfileRow row = ReadNormalizedProfileRow(matchingAccounts);
            return row == null
                ? null
                : new OwnPlayerProfile
                {
                    Username = row.Username,
                    Email = row.Email,
                    AccountCreatedAtUtc = row.AccountCreatedAtUtc,
                    Biography = row.Biography,
                    TotalXp = row.TotalXp,
                    Level = row.Level
                };
        }

        private static PlayerProfileRow ReadNormalizedProfileRow(IQueryable<User> matchingActiveAccounts)
        {
            PlayerProfileRow row = matchingActiveAccounts.Select(account => new PlayerProfileRow
            {
                IdUser = account.IdUser,
                Username = account.Username,
                Email = account.Email,
                AccountCreatedAtUtc = account.CreatedAt,
                Biography = account.PlayerProfile == null ? string.Empty : account.PlayerProfile.Biography,
                TotalXp = account.Experience == null ? 0L : account.Experience.TotalXP
            }).SingleOrDefault();
            if (row != null)
            {
                row.AccountCreatedAtUtc = DateTime.SpecifyKind(row.AccountCreatedAtUtc, DateTimeKind.Utc);
                row.Biography = row.Biography ?? string.Empty;
                row.Level = MissionExperiencePolicy.CalculateLevelProgress(row.TotalXp).Level;
            }

            return row;
        }

        private string SaveBiographyInTransaction(TrickTakingMissionsBDEntities context,
            int authenticatedAccountUserId, string biography)
        {
            string savedBiography;
            using (DbContextTransaction transaction = context.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                savedBiography = SaveBiography(context, authenticatedAccountUserId, biography);
                transaction.Commit();
            }

            return savedBiography;
        }

        private string SaveBiography(TrickTakingMissionsBDEntities context, int accountUserId, string biography)
        {
            PlayerProfile profile = GetOrCreateProfile(context, accountUserId);
            profile.Biography = biography;
            profile.UpdatedAt = DateTime.UtcNow;
            context.SaveChanges();
            return profile.Biography;
        }

        private static PlayerProfileImageData[] ReadProfileImages(TrickTakingMissionsBDEntities context,
            int[] profileOwnerUserIds)
        {
            List<StoredProfileImageReference> storedProfiles = context.PlayerProfile.AsNoTracking()
                .Where(profile => profileOwnerUserIds.Contains(profile.IdUser) &&
                    profile.User.Status == ActiveAccountStatus)
                .Select(profile => new StoredProfileImageReference
                {
                    IdUser = profile.IdUser,
                    AvatarPath = profile.AvatarPath
                }).ToList();
            return profileOwnerUserIds.Select(ownerId => new PlayerProfileImageData
            {
                ProfileOwnerUserId = ownerId,
                ProfileImageId = ParseProfileImageId(storedProfiles
                    .FirstOrDefault(profile => profile.IdUser == ownerId)?.AvatarPath)
            }).ToArray();
        }

        private Guid ReplaceProfileImageInTransaction(TrickTakingMissionsBDEntities context,
            int authenticatedAccountUserId, Guid profileImageId)
        {
            Guid previousImageId;
            using (DbContextTransaction transaction = context.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                PlayerProfile profile = GetOrCreateProfile(context, authenticatedAccountUserId);
                previousImageId = ParseProfileImageId(profile.AvatarPath);
                profile.AvatarPath = BuildProfileImagePath(profileImageId);
                profile.UpdatedAt = DateTime.UtcNow;
                context.SaveChanges();
                transaction.Commit();
            }

            return previousImageId;
        }

        private PlayerProfile GetOrCreateProfile(TrickTakingMissionsBDEntities context, int authenticatedAccountUserId)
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

        private static string BuildProfileImagePath(Guid profileImageId)
        {
            return ProfileImageFilePrefix + profileImageId.ToString(GuidFormatN) + ProfileImageFileExtension;
        }

        private static void EnsureActiveAccountForUpdate(TrickTakingMissionsBDEntities context, int accountUserId)
        {
            int activeAccounts = context.Database.SqlQuery<int>(
                "SELECT COUNT(*) FROM dbo.[User] WITH (UPDLOCK,HOLDLOCK) " +
                "WHERE IdUser=@AccountUserId AND Status=@ActiveStatus",
                new SqlParameter("@AccountUserId", accountUserId),
                new SqlParameter("@ActiveStatus", ActiveAccountStatus)).Single();
            if (activeAccounts != 1)
            {
                throw new InvalidOperationException(ProfileOwnerNotFoundMessage);
            }
        }

        private sealed class PlayerProfileRow
        {
            public int IdUser { get; set; }

            public string Username { get; set; }

            public string Email { get; set; }

            public DateTime AccountCreatedAtUtc { get; set; }

            public string Biography { get; set; }

            public long TotalXp { get; set; }

            public int Level { get; set; }
        }

        private sealed class StoredProfileImageReference
        {
            public int IdUser { get; set; }

            public string AvatarPath { get; set; }
        }
    }
}
