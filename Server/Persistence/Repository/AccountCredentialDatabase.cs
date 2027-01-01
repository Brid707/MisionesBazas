using System;
using System.Configuration;
using System.Data.Entity.Core;
using System.Data.SqlClient;

using Application.Models;
using Application.Ports;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Persistence.Repository
{
    /// <summary>Translates known storage failures while leaving programming defects visible.</summary>
    internal sealed class AccountCredentialDatabase
    {
        private const string StorageFailureMessage = "Account credential storage is unavailable.";
        private const string StorageFailureTemplate = "Account credential storage failed with {ExceptionType}.";
        private readonly ILoggerService _logger;
        private readonly Func<SqlConnection> _openConnection;

        internal AccountCredentialDatabase(ILoggerService logger, IDatabaseRecoveryMonitor recoveryMonitor)
            : this(logger, () => PersistenceSqlConnection.OpenBounded(recoveryMonitor))
        {
        }

        internal AccountCredentialDatabase(ILoggerService logger, Func<SqlConnection> openConnection)
        {
            _logger = logger;
            _openConnection = openConnection;
        }

        internal T Execute<T>(Func<AccountCredentialSqlSession, T> operation)
        {
            T result;
            try
            {
                result = ExecuteTransaction(operation);
            }
            catch (AccountCredentialStorageException ex)
            {
                LogFailure(ex.InnerException?.GetType().Name ?? ex.GetType().Name);
                throw;
            }
            catch (EntityException ex)
            {
                LogFailure(ex.GetType().Name);
                throw new AccountCredentialStorageException(StorageFailureMessage, ex);
            }
            catch (ConfigurationErrorsException ex)
            {
                LogFailure(ex.GetType().Name);
                throw new AccountCredentialStorageException(StorageFailureMessage, ex);
            }
            catch (SqlException ex)
            {
                LogFailure(ex.GetType().Name);
                throw new AccountCredentialStorageException(StorageFailureMessage, ex);
            }
            return result;
        }

        private SqlConnection OpenConfiguredConnection()
        {
            SqlConnection connection;
            try
            {
                connection = _openConnection();
            }
            catch (InvalidOperationException ex)
            {
                throw new AccountCredentialStorageException(StorageFailureMessage, ex);
            }
            catch (ArgumentException ex)
            {
                throw new AccountCredentialStorageException(StorageFailureMessage, ex);
            }
            return connection;
        }

        private T ExecuteTransaction<T>(Func<AccountCredentialSqlSession, T> operation)
        {
            T result;
            using (SqlConnection connection = OpenConfiguredConnection())
            {
                using (var session = new AccountCredentialSqlSession(connection))
                {
                    result = operation(session);
                    session.Commit();
                }
            }
            return result;
        }

        private void LogFailure(string exceptionType)
        {
            _logger.Warning(StorageFailureTemplate, exceptionType);
        }
    }
}
