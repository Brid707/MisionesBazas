using System.Data.SqlClient;
using Persistence.Entities;

namespace Persistence.Repository
{
    /// <summary>
    /// Opens SQL Server connections configured from the EF context with bounded connection timeout and no retries.
    /// </summary>
    internal static class PersistenceSqlConnection
    {
        private const int DefaultConnectionTimeoutSeconds = 4;
        private const int DefaultConnectionRetryCount = 0;

        internal static SqlConnection OpenBounded()
        {
            string connectionString = ReadBoundedConnectionString();
            SqlConnection connection = new SqlConnection(connectionString);
            bool isOpened = false;
            try
            {
                connection.Open();
                isOpened = true;
            }
            finally
            {
                if (!isOpened)
                {
                    connection.Dispose();
                }
            }

            return connection;
        }

        internal static string ReadBoundedConnectionString()
        {
            string connectionString;
            using (TrickTakingMissionsBDEntities context = new TrickTakingMissionsBDEntities())
            {
                SqlConnectionStringBuilder builder = new SqlConnectionStringBuilder(
                    context.Database.Connection.ConnectionString)
                {
                    ConnectTimeout = DefaultConnectionTimeoutSeconds,
                    ConnectRetryCount = DefaultConnectionRetryCount
                };
                connectionString = builder.ConnectionString;
            }

            return connectionString;
        }
    }
}
