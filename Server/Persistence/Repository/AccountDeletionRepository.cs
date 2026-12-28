using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Data.Entity.Core;
using System.Data.SqlClient;
using System.Linq;
using Application.Models;
using Application.Ports;
using Persistence.Entities;

namespace Persistence.Repository
{
    /// <summary>Removes personal fields and social relationships atomically, preserving technical history.</summary>
    public sealed class AccountDeletionRepository : IAccountDeletionRepository
    {
        private const int DeletionCommandTimeoutSeconds = 5;
        private const byte ActiveAccountStatus = 1;
        private const byte DeletedAccountStatus = 2;
        private const string DeletedUsernamePrefix = "deleted_";
        private const string PersistenceFailureMessage = "Account anonymization could not be confirmed.";

        private readonly Func<TrickTakingMissionsBDEntities> _createContext;

        public AccountDeletionRepository()
        {
            _createContext = () => new TrickTakingMissionsBDEntities();
        }

        public AccountDeletionRepository(Func<TrickTakingMissionsBDEntities> createContext)
        {
            _createContext = createContext;
        }

        public AccountAnonymizationOutcome AnonymizeAccount(int accountUserId, string currentPasswordHash)
        {
            AccountAnonymizationOutcome receipt;
            bool hasCommitStarted = false;
            try
            {
                using (TrickTakingMissionsBDEntities context = _createContext())
                using (DbContextTransaction transaction = context.Database.BeginTransaction(
                    IsolationLevel.Serializable))
                {
                    context.Database.CommandTimeout = DeletionCommandTimeoutSeconds;
                    receipt = AnonymizeUnderTransaction(context, accountUserId, currentPasswordHash);
                    hasCommitStarted = true;
                    transaction.Commit();
                }
            }
            catch (System.Configuration.ConfigurationErrorsException ex)
            {
                throw CreatePersistenceFailure(ex, hasCommitStarted);
            }
            catch (InvalidOperationException ex)
            {
                throw CreatePersistenceFailure(ex, hasCommitStarted);
            }
            catch (EntityException ex)
            {
                throw CreatePersistenceFailure(ex, hasCommitStarted);
            }
            catch (SqlException ex)
            {
                throw CreatePersistenceFailure(ex, hasCommitStarted);
            }
            catch (System.Data.Entity.Infrastructure.DbUpdateException ex)
            {
                throw CreatePersistenceFailure(ex, hasCommitStarted);
            }

            return receipt;
        }

        private static AccountDeletionPersistenceException CreatePersistenceFailure(Exception failure,
            bool hasCommitStarted)
        {
            return new AccountDeletionPersistenceException(PersistenceFailureMessage, failure, hasCommitStarted);
        }

        private static AccountAnonymizationOutcome AnonymizeUnderTransaction(TrickTakingMissionsBDEntities context,
            int accountUserId, string currentPasswordHash)
        {
            AccountAnonymizationOutcome receipt = AccountAnonymizationOutcome.CreateRejected(
                AccountDeletionStatus.InvalidPassword);
            int matchingAccounts = context.Database.SqlQuery<int>(
                "SELECT COUNT(*) FROM dbo.[User] WITH (UPDLOCK,HOLDLOCK) " +
                "WHERE IdUser=@AccountUserId AND Status=@ActiveStatus AND PasswordHash=@PasswordHash",
                new SqlParameter("@AccountUserId", accountUserId),
                new SqlParameter("@ActiveStatus", ActiveAccountStatus),
                new SqlParameter("@PasswordHash", currentPasswordHash)).Single();
            if (matchingAccounts == 1)
            {
                receipt = AnonymizePersonalData(context, accountUserId);
            }

            return receipt;
        }

        private static AccountAnonymizationOutcome AnonymizePersonalData(TrickTakingMissionsBDEntities context,
            int accountUserId)
        {
            User account = context.User.Single(user => user.IdUser == accountUserId);
            List<Friendship> socialLinks = context.Friendship.Where(link => link.IdUserLow == accountUserId ||
                link.IdUserHigh == accountUserId).ToList();
            int[] affectedAccountUserIds = socialLinks.Select(link => link.IdUserLow == accountUserId
                ? link.IdUserHigh : link.IdUserLow).Distinct().ToArray();
            Guid profileImageId = Guid.Empty;
            PlayerProfile profile = context.PlayerProfile.Find(accountUserId);
            if (profile != null)
            {
                profileImageId = PlayerProfileRepository.ParseProfileImageId(profile.AvatarPath);
                profile.DisplayName = string.Empty;
                profile.Biography = null;
                profile.AvatarPath = null;
                profile.UpdatedAt = DateTime.UtcNow;
            }
            context.Database.ExecuteSqlCommand(
                "IF OBJECT_ID(N'dbo.AccountVerificationCode', N'U') IS NOT NULL " +
                "DELETE FROM dbo.AccountVerificationCode WHERE IdUser=@AccountUserId " +
                "OR (IdUser IS NULL AND Email=@AccountEmail)",
                new SqlParameter("@AccountUserId", accountUserId),
                new SqlParameter("@AccountEmail", (object)account.Email ?? DBNull.Value));
            account.Status = DeletedAccountStatus;
            account.Username = DeletedUsernamePrefix + Guid.NewGuid().ToString("N");
            account.Email = null;
            account.PasswordHash = null;
            account.LastLoginAt = null;
            context.Friendship.RemoveRange(socialLinks);
            context.PlayerBlock.RemoveRange(context.PlayerBlock.Where(block =>
                block.IdBlockerUser == accountUserId || block.IdBlockedUser == accountUserId));
            context.SaveChanges();
            context.Database.ExecuteSqlCommand("UPDATE dbo.[User] SET IsEmailVerified=0 WHERE IdUser=@AccountUserId",
                new SqlParameter("@AccountUserId", accountUserId));
            return AccountAnonymizationOutcome.CreateDeleted(profileImageId, affectedAccountUserIds);
        }
    }
}
