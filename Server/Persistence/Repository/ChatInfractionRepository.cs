using System;
using System.Configuration;
using System.Data.Entity.Core;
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
        private const string PersistenceFailureTemplate =
            "Chat persistence failed for {AccountOperationName}. ExceptionType={ExceptionType}.";
        private const string StorageFailureMessage = "Chat moderation storage operation failed.";
        private const string AcquireAccountLockSql =
            "DECLARE @lockResult int; EXEC @lockResult=sys.sp_getapplock @Resource=@accountLockResource, " +
            "@LockMode='Exclusive', @LockOwner='Transaction', @LockTimeout=5000; " +
            "IF @lockResult < 0 THROW 51000, 'Unable to acquire account moderation lock.', 1;";

        private readonly ILoggerService _logger;
        private readonly Func<SqlConnection> _openModerationConnection;

        public ChatInfractionRepository(ILoggerService logger, IDatabaseRecoveryMonitor recoveryMonitor)
            : this(logger, () => PersistenceSqlConnection.OpenBounded(recoveryMonitor))
        {
        }

        internal ChatInfractionRepository(ILoggerService logger, Func<SqlConnection> openModerationConnection)
        {
            _logger = logger;
            _openModerationConnection = openModerationConnection;
        }

        public ChatAccountInfractionState GetAccountInfractionState(int accountUserId)
        {
            return ExecutePersistenceOperation(connection => SqlChatInfractionTransactionContext.ReadAccountState(
                connection, null, accountUserId), nameof(GetAccountInfractionState));
        }

        public ChatInfractionRecord ExecuteUnderAccountLock(int accountUserId,
            Func<IChatInfractionTransactionContext, ChatInfractionRecord> transactionOperation)
        {
            return ExecutePersistenceOperation(connection =>
            {
                using (SqlTransaction transaction = connection.BeginTransaction())
                {
                    AcquireAccountLock(transaction, accountUserId);
                    IChatInfractionTransactionContext context = new SqlChatInfractionTransactionContext(transaction);
                    ChatInfractionRecord record = transactionOperation(context);
                    transaction.Commit();
                    return record;
                }
            }, nameof(ExecuteUnderAccountLock));
        }

        private T ExecutePersistenceOperation<T>(Func<SqlConnection, T> persistenceOperation, string operationName)
        {
            T result;
            bool isOpeningConnection = true;
            try
            {
                using (SqlConnection connection = _openModerationConnection())
                {
                    isOpeningConnection = false;
                    result = persistenceOperation(connection);
                }
            }
            catch (SqlException ex)
            {
                LogFailure(operationName, ex.GetType().Name);
                throw new ChatModerationPersistenceException(StorageFailureMessage, ex);
            }
            catch (EntityException ex)
            {
                LogFailure(operationName, ex.GetType().Name);
                throw new ChatModerationPersistenceException(StorageFailureMessage, ex);
            }
            catch (ConfigurationErrorsException ex)
            {
                LogFailure(operationName, ex.GetType().Name);
                throw new ChatModerationPersistenceException(StorageFailureMessage, ex);
            }
            catch (InvalidOperationException ex)
            {
                LogFailure(operationName, ex.GetType().Name);
                throw new ChatModerationPersistenceException(StorageFailureMessage, ex);
            }
            catch (ArgumentException ex) when (isOpeningConnection)
            {
                LogFailure(operationName, ex.GetType().Name);
                throw new ChatModerationPersistenceException(StorageFailureMessage, ex);
            }
            return result;
        }

        private void LogFailure(string operationName, string exceptionType)
        {
            _logger.Error(PersistenceFailureTemplate, operationName, exceptionType);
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
