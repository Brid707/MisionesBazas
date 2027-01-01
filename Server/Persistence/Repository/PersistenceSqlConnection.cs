using System.Data.SqlClient;
using Persistence.Entities;

namespace Persistence.Repository
{
    /// <summary>
    /// Configures SQL Server connections and EF contexts with bounded connection timeout and no retries.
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
            using (TrickTakingMissionsBDEntities context = CreateBoundedContext())
            {
                connectionString = context.Database.Connection.ConnectionString;
            }

            return connectionString;
        }

        internal static TrickTakingMissionsBDEntities CreateBoundedContext()
        {
            var context = new TrickTakingMissionsBDEntities();
            var builder = new SqlConnectionStringBuilder(context.Database.Connection.ConnectionString)
            {
                ConnectTimeout = DefaultConnectionTimeoutSeconds,
                ConnectRetryCount = DefaultConnectionRetryCount
            };
            context.Database.Connection.ConnectionString = builder.ConnectionString;
            return context;
        }
    }
}
