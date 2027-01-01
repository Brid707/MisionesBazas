using System.Data.SqlClient;
using Application.Ports;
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

        internal static SqlConnection OpenBounded(IDatabaseRecoveryMonitor recoveryMonitor)
        {
            return Open(ReadBoundedConnectionString(), recoveryMonitor);
        }

        internal static SqlConnection Open(string connectionString, IDatabaseRecoveryMonitor recoveryMonitor)
        {
            var connection = new SqlConnection(connectionString);
            bool isOpened = false;
            try
            {
                connection.Open();
                isOpened = true;
            }
            catch (SqlException ex)
            {
                recoveryMonitor.ReportFailure(ex);
                throw;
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

        /// <summary>Attempts a real connection outside the pool, whose blocking period would hide a recovery.</summary>
        internal static void ProbeConnection()
        {
            var builder = new SqlConnectionStringBuilder(ReadBoundedConnectionString())
            {
                Pooling = false
            };
            using (var connection = new SqlConnection(builder.ConnectionString))
            {
                connection.Open();
            }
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
