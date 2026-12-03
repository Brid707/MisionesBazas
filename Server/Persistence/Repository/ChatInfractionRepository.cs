using System;
using System.Data.SqlClient;

using Application.Models;
using Application.Ports;
using Domain;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Persistence.Repository
{
    /// <summary>Commits per-account moderation decisions with SQL transaction locks and replay protection.</summary>
    public sealed class ChatInfractionRepository : IChatInfractionRepository
    {
        private const string AccountLockResourceParameter = "@accountLockResource";
        private const string AccountLockResourcePrefix = "ChatModerationAccount:";
        private const string PersistenceFailureTemplate = "Chat persistence failed for {AccountOperationName}.";
        private const string StorageFailureMessage = "Chat moderation storage operation failed.";
        private const string AcquireAccountLockSql =
            "DECLARE @lockResult int; EXEC @lockResult=sys.sp_getapplock @Resource=@accountLockResource, " +
            "@LockMode='Exclusive', @LockOwner='Transaction', @LockTimeout=5000; " +
            "IF @lockResult < 0 THROW 51000, 'Unable to acquire account moderation lock.', 1;";

        private readonly ILoggerService _logger;

        public ChatInfractionRepository(ILoggerService logger)
        {
            _logger = logger;
        }

        public ChatAccountInfractionState GetAccountInfractionState(int accountUserId)
        {
            ChatAccountInfractionState accountInfractionState;
            try
            {
                using (SqlConnection moderationConnection = ModerationDatabaseConnection.Open())
                {
                    accountInfractionState = SqlChatInfractionTransactionContext.ReadAccountState(
                        moderationConnection, null, accountUserId);
                }
            }
            catch (SqlException ex)
            {
                _logger.Error(ex, PersistenceFailureTemplate, nameof(GetAccountInfractionState));
                throw new ChatModerationPersistenceException(StorageFailureMessage, ex);
            }
            catch (InvalidOperationException ex)
            {
                _logger.Error(ex, PersistenceFailureTemplate, nameof(GetAccountInfractionState));
                throw new ChatModerationPersistenceException(StorageFailureMessage, ex);
            }

            return accountInfractionState;
        }

        public ChatInfractionRecord ExecuteUnderAccountLock(int accountUserId,
            Func<IChatInfractionTransactionContext, ChatInfractionRecord> transactionOperation)
        {
            ChatInfractionRecord recordedChatInfraction;
            try
            {
                using (SqlConnection moderationConnection = ModerationDatabaseConnection.Open())
                using (SqlTransaction moderationTransaction = moderationConnection.BeginTransaction())
                {
                    AcquireAccountLock(moderationTransaction, accountUserId);
                    IChatInfractionTransactionContext transactionContext =
                        new SqlChatInfractionTransactionContext(moderationTransaction);
                    recordedChatInfraction = transactionOperation(transactionContext);
                    moderationTransaction.Commit();
                }
            }
            catch (SqlException ex)
            {
                _logger.Error(ex, PersistenceFailureTemplate, nameof(ExecuteUnderAccountLock));
                throw new ChatModerationPersistenceException(StorageFailureMessage, ex);
            }
            catch (InvalidOperationException ex)
            {
                _logger.Error(ex, PersistenceFailureTemplate, nameof(ExecuteUnderAccountLock));
                throw new ChatModerationPersistenceException(StorageFailureMessage, ex);
            }

            return recordedChatInfraction;
        }

        private static void AcquireAccountLock(SqlTransaction moderationTransaction, int accountUserId)
        {
            using (SqlCommand moderationCommand = new SqlCommand(AcquireAccountLockSql,
                moderationTransaction.Connection, moderationTransaction))
            {
                moderationCommand.Parameters.AddWithValue(AccountLockResourceParameter,
                    AccountLockResourcePrefix + accountUserId);
                moderationCommand.ExecuteNonQuery();
            }
        }
    }
}
