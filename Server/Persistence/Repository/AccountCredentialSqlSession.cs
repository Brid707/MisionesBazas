using System;
using System.Data;
using System.Data.SqlClient;
using System.Reflection;

namespace Persistence.Repository
{
    /// <summary>Owns one serializable credential transaction and parameterizes its fixed SQL statements.</summary>
    internal sealed class AccountCredentialSqlSession : IDisposable
    {
        private const int CredentialCommandTimeoutSeconds = 5;
        private readonly SqlConnection _connection;
        private readonly SqlTransaction _transaction;
        public AccountCredentialSqlSession(SqlConnection connection)
        {
            _connection = connection;
            _transaction = connection.BeginTransaction(IsolationLevel.Serializable);
        }

        internal SqlCommand Command(string sql, object parameters)
        {
            var command = new SqlCommand(sql, _connection, _transaction)
            {
                CommandTimeout = CredentialCommandTimeoutSeconds
            };
            foreach (PropertyInfo property in parameters.GetType().GetProperties())
            {
                command.Parameters.AddWithValue("@" + property.Name, property.GetValue(parameters) ?? DBNull.Value);
            }

            return command;
        }

        internal int Execute(string sql, object parameters)
        {
            int affected;
            using (SqlCommand command = Command(sql, parameters))
            {
                affected = command.ExecuteNonQuery();
            }

            return affected;
        }

        internal object Scalar(string sql, object parameters)
        {
            object value;
            using (SqlCommand command = Command(sql, parameters))
            {
                value = command.ExecuteScalar();
            }

            return value;
        }

        internal void Commit()
        {
            _transaction.Commit();
        }

        public void Dispose()
        {
            _transaction.Dispose();
        }
    }
}
