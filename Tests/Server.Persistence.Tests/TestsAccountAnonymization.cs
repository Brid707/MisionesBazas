using System;
using System.Data.Entity.Core.EntityClient;
using System.Data.SqlClient;
using System.IO;
using System.Threading.Tasks;

using Application.Models;
using NSubstitute;
using NUnit.Framework;
using Persistence.Entities;
using Persistence.Repository;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Server.Persistence.Tests
{
    [TestFixture]
    [NonParallelizable]
    [Category("SqlIntegration")]
    public sealed class TestsAccountAnonymization
    {
        private const string DatabasePrefix = "MisionesBazasDeletionTests_";
        private const string ServerVariableName = "MISIONES_BAZAS_TEST_SQL_SERVER";
        private const string OptInVariableName = "MISIONES_BAZAS_RUN_SQL_TESTS";
        private const int AccountUserId = 7;
        private static readonly string PasswordHash = new string('A', 64);
        private static readonly Guid ProfileImageId = new Guid("7f145d61-3619-4581-bf46-992f39288649");
        private bool _isDatabaseCreated;
        private string _databaseName;
        private string _masterConnectionString;
        private string _testConnectionString;
        private AccountDeletionRepository _repository;

        [OneTimeSetUp]
        public void CreateIsolatedDatabase()
        {
            if (Environment.GetEnvironmentVariable(OptInVariableName) != "1")
            {
                Assert.Ignore("SQL integration tests require explicit opt-in and create an isolated scratch database.");
            }
            _databaseName = DatabasePrefix + Guid.NewGuid().ToString("N");
            var settings = new SqlConnectionStringBuilder
            {
                DataSource = Environment.GetEnvironmentVariable(ServerVariableName) ?? @".\SQLEXPRESS",
                InitialCatalog = "master",
                IntegratedSecurity = true,
                ConnectTimeout = 5
            };
            _masterConnectionString = settings.ConnectionString;
            ExecuteSql(_masterConnectionString, "CREATE DATABASE [" + _databaseName + "]");
            _isDatabaseCreated = true;
            settings.InitialCatalog = _databaseName;
            _testConnectionString = settings.ConnectionString;
            ExecuteSql(_testConnectionString, File.ReadAllText(Path.Combine(TestContext.CurrentContext.TestDirectory,
                "AccountDeletionFixture.sql")));
            _repository = new AccountDeletionRepository(CreateContext);
        }

        [SetUp]
        public void SeedAccounts()
        {
            ExecuteSql(_testConnectionString,
                "IF OBJECT_ID('dbo.RejectAnonymization','TR') IS NOT NULL DROP TRIGGER dbo.RejectAnonymization; " +
                "DELETE dbo.AccountVerificationCode; DELETE dbo.Friendship; DELETE dbo.PlayerBlock; " +
                "DELETE dbo.TechnicalHistory; " +
                "DELETE dbo.Experience; DELETE dbo.PlayerProfile; DELETE dbo.[User]; " +
                "INSERT dbo.[User] VALUES(7,'FixtureOwner','fixture@example.invalid',REPLICATE('A',64),1," +
                "SYSUTCDATETIME(),NULL,1),(9,'FixtureFriend',NULL,NULL,1,SYSUTCDATETIME(),NULL,1)," +
                "(11,'FixtureRequester',NULL,NULL,1,SYSUTCDATETIME(),NULL,1); " +
                "INSERT dbo.PlayerProfile VALUES(7,'FixtureOwner'," +
                "'Avatar_Profile_7f145d6136194581bf46992f39288649.png','Private biography',SYSUTCDATETIME(),NULL); " +
                "INSERT dbo.Friendship VALUES(7,9,1,2,SYSUTCDATETIME(),NULL)," +
                "(7,11,0,1,SYSUTCDATETIME(),NULL); " +
                "INSERT dbo.PlayerBlock VALUES(7,11,SYSUTCDATETIME()); " +
                "INSERT dbo.TechnicalHistory VALUES(7,42); " +
                "INSERT dbo.AccountVerificationCode VALUES(7,'fixture@example.invalid','fixture-code')," +
                "(9,'other@example.invalid','other-code');");
        }

        [OneTimeTearDown]
        public void DropIsolatedDatabase()
        {
            if (_isDatabaseCreated && !string.IsNullOrEmpty(_databaseName) && _databaseName.StartsWith(DatabasePrefix,
                StringComparison.Ordinal) && Guid.TryParseExact(_databaseName.Substring(DatabasePrefix.Length),
                    "N", out Guid _))
            {
                SqlConnection.ClearAllPools();
                ExecuteSql(_masterConnectionString, "ALTER DATABASE [" + _databaseName +
                    "] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [" + _databaseName + "];");
            }
        }

        [Test]
        public void AnonymizeAccount_ValidCredential_RemovesPersonalFields()
        {
            string expected = "2|1|1|1|1|1|0";

            _repository.AnonymizeAccount(AccountUserId, PasswordHash);

            Assert.That(ReadScalar("SELECT CONCAT(Status,'|',IIF(Username LIKE 'deleted_%',1,0),'|'," +
                "IIF(Email IS NULL,1,0),'|',IIF(PasswordHash IS NULL,1,0),'|'," +
                "IIF(p.Biography IS NULL,1,0),'|',IIF(p.AvatarPath IS NULL,1,0),'|',IsEmailVerified) " +
                "FROM dbo.[User] u JOIN dbo.PlayerProfile p ON p.IdUser=u.IdUser WHERE u.IdUser=7"),
                Is.EqualTo(expected));
        }

        [Test]
        public void AnonymizeAccount_ValidCredential_RemovesAcceptedAndPendingLinks()
        {
            int expectedLinkCount = 0;

            _repository.AnonymizeAccount(AccountUserId, PasswordHash);

            Assert.That(ReadScalar("SELECT COUNT(*) FROM dbo.Friendship WHERE IdUserLow=7 OR IdUserHigh=7"),
                Is.EqualTo(expectedLinkCount));
        }

        [Test]
        public void AnonymizeAccount_ValidCredential_RemovesBlocks()
        {
            int expectedBlockCount = 0;

            _repository.AnonymizeAccount(AccountUserId, PasswordHash);

            Assert.That(ReadScalar("SELECT COUNT(*) FROM dbo.PlayerBlock WHERE IdBlockerUser=7 OR IdBlockedUser=7"),
                Is.EqualTo(expectedBlockCount));
        }

        [Test]
        public void AnonymizeAccount_ValidCredential_PreservesTechnicalHistory()
        {
            int expectedHistoryCount = 1;

            _repository.AnonymizeAccount(AccountUserId, PasswordHash);

            Assert.That(ReadScalar("SELECT COUNT(*) FROM dbo.TechnicalHistory WHERE IdUser=7"),
                Is.EqualTo(expectedHistoryCount));
        }

        [Test]
        public void AnonymizeAccount_InvalidPassword_PreservesAccount()
        {
            string invalidHash = new string('B', 64);

            _repository.AnonymizeAccount(AccountUserId, invalidHash);

            Assert.That(ReadScalar("SELECT Username FROM dbo.[User] WHERE IdUser=7"), Is.EqualTo("FixtureOwner"));
        }

        [Test]
        public void AnonymizeAccount_TransactionRejected_RollsBackAllChanges()
        {
            ExecuteSql(_testConnectionString, "CREATE TRIGGER dbo.RejectAnonymization ON dbo.[User] AFTER UPDATE " +
                "AS THROW 51000,'Fixture rejection',1;");
            bool hasFailed = false;

            try
            {
                _repository.AnonymizeAccount(AccountUserId, PasswordHash);
            }
            catch (AccountDeletionPersistenceException)
            {
                hasFailed = true;
            }

            Assert.That(hasFailed && (string)ReadScalar("SELECT CONCAT(Username,'|',Status,'|'," +
                "(SELECT COUNT(*) FROM dbo.Friendship),'|',(SELECT Biography FROM dbo.PlayerProfile WHERE IdUser=7)) " +
                "FROM dbo.[User] WHERE IdUser=7") == "FixtureOwner|1|2|Private biography", Is.True);
        }

        [Test]
        public void GetPublicProfile_DeletedAccount_ReturnsNotFound()
        {
            _repository.AnonymizeAccount(AccountUserId, PasswordHash);
            var profiles = new PlayerProfileRepository(Substitute.For<ILoggerService>(), CreateContext);

            PublicPlayerProfile profile = profiles.GetPublicProfile(AccountUserId, null);

            Assert.That(profile, Is.Null);
        }

        [Test]
        public void IsProfileImageAvailable_DeletedAccount_RejectsOldIdentifier()
        {
            _repository.AnonymizeAccount(AccountUserId, PasswordHash);
            var profiles = new PlayerProfileRepository(Substitute.For<ILoggerService>(), CreateContext);

            bool isAvailable = profiles.IsProfileImageAvailable(ProfileImageId);

            Assert.That(isAvailable, Is.False);
        }

        [Test]
        public async Task CreateFriendRequestAsync_DeletedTarget_DoesNotRestoreLinkAsync()
        {
            _repository.AnonymizeAccount(AccountUserId, PasswordHash);
            var friendships = new FriendshipRepository(Substitute.For<ILoggerService>(), CreateContext);

            try
            {
                await friendships.CreateFriendRequestAsync(9, AccountUserId);
            }
            catch (InvalidOperationException)
            {
                // The existing friendship use case translates this rejected persistence operation.
            }

            Assert.That(ReadScalar("SELECT COUNT(*) FROM dbo.Friendship"), Is.EqualTo(0));
        }

        [Test]
        public void AnonymizeAccount_LegacyCodes_RemovesOnlyOwnRows()
        {
            int expectedRemainingOtherCodes = 1;

            _repository.AnonymizeAccount(AccountUserId, PasswordHash);

            Assert.That(ReadScalar("SELECT COUNT(*) FROM dbo.AccountVerificationCode WHERE IdUser=9"),
                Is.EqualTo(expectedRemainingOtherCodes));
        }

        [Test]
        public void AnonymizeAccount_LegacyCodes_RemovesOwnRows()
        {
            int expectedOwnCodes = 0;

            _repository.AnonymizeAccount(AccountUserId, PasswordHash);

            Assert.That(ReadScalar("SELECT COUNT(*) FROM dbo.AccountVerificationCode WHERE IdUser=7"),
                Is.EqualTo(expectedOwnCodes));
        }

        [Test]
        public void BlockPlayer_DeletedTarget_DoesNotRestoreRelationship()
        {
            _repository.AnonymizeAccount(AccountUserId, PasswordHash);
            var friendships = new FriendshipRepository(Substitute.For<ILoggerService>(), CreateContext);

            try
            {
                friendships.BlockPlayer(9, AccountUserId);
            }
            catch (InvalidOperationException)
            {
                // Rejected at the same account-state guard as a new friend request.
            }

            Assert.That(ReadScalar("SELECT COUNT(*) FROM dbo.PlayerBlock"), Is.EqualTo(0));
        }

        [Test]
        public void UpdateBiography_DeletedAccount_DoesNotRestorePersonalData()
        {
            _repository.AnonymizeAccount(AccountUserId, PasswordHash);
            var profiles = new PlayerProfileRepository(Substitute.For<ILoggerService>(), CreateContext);

            try
            {
                profiles.UpdateBiography(AccountUserId, "Should never be stored");
            }
            catch (PlayerProfileUnavailableException)
            {
                // The active-account write guard rejects stale profile mutations.
            }

            Assert.That(ReadScalar("SELECT COUNT(*) FROM dbo.PlayerProfile WHERE IdUser=7 AND Biography IS NOT NULL"),
                Is.EqualTo(0));
        }

        [Test]
        public void ReplaceProfileImage_DeletedAccount_DoesNotRestoreAvatar()
        {
            _repository.AnonymizeAccount(AccountUserId, PasswordHash);
            var profiles = new PlayerProfileRepository(Substitute.For<ILoggerService>(), CreateContext);

            try
            {
                profiles.ReplaceProfileImage(AccountUserId, Guid.NewGuid());
            }
            catch (InvalidOperationException)
            {
                // The active-account write guard rejects stale photo mutations.
            }

            Assert.That(ReadScalar("SELECT COUNT(*) FROM dbo.PlayerProfile WHERE IdUser=7 AND AvatarPath IS NOT NULL"),
                Is.EqualTo(0));
        }

        private TrickTakingMissionsBDEntities CreateContext()
        {
            var settings = new EntityConnectionStringBuilder
            {
                Metadata = "res://*/TrickTakingMissionsModel.csdl|res://*/TrickTakingMissionsModel.ssdl|" +
                    "res://*/TrickTakingMissionsModel.msl",
                Provider = "System.Data.SqlClient",
                ProviderConnectionString = _testConnectionString
            };
            return new TrickTakingMissionsBDEntities(new EntityConnection(settings.ConnectionString), true);
        }

        private object ReadScalar(string sql)
        {
            object result;
            using (var connection = new SqlConnection(_testConnectionString))
            using (var command = new SqlCommand(sql, connection))
            {
                connection.Open();
                result = command.ExecuteScalar();
            }

            return result;
        }

        private static void ExecuteSql(string connectionString, string sql)
        {
            using (var connection = new SqlConnection(connectionString))
            using (var command = new SqlCommand(sql, connection))
            {
                connection.Open();
                command.ExecuteNonQuery();
            }
        }
    }
}
