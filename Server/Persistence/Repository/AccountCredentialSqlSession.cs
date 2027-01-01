using System;
using System.Data;
using System.Data.SqlClient;
using System.Reflection;

using Application.Models;

namespace Persistence.Repository
{
    /// <summary>Owns one serializable credential transaction and parameterizes its fixed SQL statements.</summary>
    internal sealed class AccountCredentialSqlSession : IDisposable
    {
        private const int CredentialCommandTimeoutSeconds = 5;
        private const string SqlParameterPrefix = "@";
        private const string ProviderStateFailureMessage = "The account credential database operation is unavailable.";
        private readonly SqlConnection _connection;
        private readonly SqlTransaction _transaction;
        public AccountCredentialSqlSession(SqlConnection connection)
        {
            _connection = connection;
            _transaction = ExecuteProviderOperation(() => connection.BeginTransaction(IsolationLevel.Serializable));
        }

        internal SqlCommand CreateCommand(string sql, object parameters)
        {
            var command = new SqlCommand(sql, _connection, _transaction)
            {
                CommandTimeout = CredentialCommandTimeoutSeconds
            };
            foreach (PropertyInfo property in parameters.GetType().GetProperties())
            {
                command.Parameters.AddWithValue(SqlParameterPrefix + property.Name,
                    property.GetValue(parameters) ?? DBNull.Value);
            }

            return command;
        }

        internal int Execute(string sql, object parameters)
        {
            int affected;
            using (SqlCommand command = CreateCommand(sql, parameters))
            {
                affected = ExecuteProviderOperation(command.ExecuteNonQuery);
            }

            return affected;
        }

        internal object ExecuteScalar(string sql, object parameters)
        {
            object value;
            using (SqlCommand command = CreateCommand(sql, parameters))
            {
                value = ExecuteProviderOperation(command.ExecuteScalar);
            }

            return value;
        }

        internal void Commit()
        {
            try
            {
                _transaction.Commit();
            }
            catch (InvalidOperationException ex)
            {
                throw new AccountCredentialStorageException(ProviderStateFailureMessage, ex);
            }
        }

        internal static T ExecuteProviderOperation<T>(Func<T> operation)
        {
            T result;
            try
            {
                result = operation();
            }
            catch (InvalidOperationException ex)
            {
                throw new AccountCredentialStorageException(ProviderStateFailureMessage, ex);
            }
            return result;
        }

        public void Dispose()
        {
            _transaction.Dispose();
        }
    }
}
