using System;
using System.Configuration;
using System.Data.Entity.Core;
using System.Data.SqlClient;
using Application.Models;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Persistence.Repository
{
    /// <summary>Bounds SQL access and logs only a sanitized failure category, never query parameters.</summary>
    internal sealed class AccountCredentialDatabase
    {
        private const string StorageFailureTemplate = "Account credential storage failed with {ExceptionType}.";
        private const string StorageUnavailableMessage = "Account credential storage is unavailable.";

        private readonly ILoggerService _logger;

        internal AccountCredentialDatabase(ILoggerService logger)
        {
            _logger = logger;
        }

        internal T Execute<T>(Func<AccountCredentialSqlSession, T> operation)
        {
            T result;
            try
            {
                result = ExecuteTransaction(operation);
            }
            catch (EntityException ex)
            {
                throw TranslateFailure(ex);
            }
            catch (ConfigurationErrorsException ex)
            {
                throw TranslateFailure(ex);
            }
            catch (SqlException ex)
            {
                throw TranslateFailure(ex);
            }
            catch (InvalidOperationException ex)
            {
                throw TranslateFailure(ex);
            }

            return result;
        }

        private static T ExecuteTransaction<T>(Func<AccountCredentialSqlSession, T> operation)
        {
            T result;
            using (SqlConnection connection = PersistenceSqlConnection.OpenBounded())
            using (var session = new AccountCredentialSqlSession(connection))
            {
                result = operation(session);
                session.Commit();
            }

            return result;
        }

        private AccountCredentialStorageException TranslateFailure(Exception failure)
        {
            _logger.Error(failure, StorageFailureTemplate, failure.GetType().Name);
            return new AccountCredentialStorageException(StorageUnavailableMessage, failure);
        }
    }
}
