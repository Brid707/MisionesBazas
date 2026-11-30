using System;
using System.Data.SqlClient;

using Application.Models;
using Persistence.Entities;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Persistence.Repository
{
    /// <summary>Bounds SQL access and logs only a sanitized failure category, never query parameters.</summary>
    internal sealed class AccountCredentialDatabase
    {
        private const int CredentialConnectionTimeoutSeconds = 4;
        private const int CredentialConnectionRetryCount = 0;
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
            catch (System.Data.Entity.Core.EntityException ex)
            {
                throw TranslateFailure(ex);
            }
            catch (System.Configuration.ConfigurationErrorsException ex)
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

        private static string ReadConnectionString()
        {
            string connectionString;
            using (var context = new TrickTakingMissionsBDEntities())
            {
                var settings = new SqlConnectionStringBuilder(context.Database.Connection.ConnectionString)
                {
                    ConnectTimeout = CredentialConnectionTimeoutSeconds,
                    ConnectRetryCount = CredentialConnectionRetryCount
                };
                connectionString = settings.ConnectionString;
            }

            return connectionString;
        }

        private static T ExecuteTransaction<T>(Func<AccountCredentialSqlSession, T> operation)
        {
            T result;
            using (var connection = new SqlConnection(ReadConnectionString()))
            {
                connection.Open();
                using (var session = new AccountCredentialSqlSession(connection))
                {
                    result = operation(session);
                    session.Commit();
                }
            }

            return result;
        }

        private AccountCredentialStorageException TranslateFailure(Exception failure)
        {
            _logger.Warning("Account credential storage failed with {ExceptionType}.", failure.GetType().Name);
            return new AccountCredentialStorageException("Account credential storage is unavailable.", failure);
        }
    }
}
