using System.Data.SqlClient;
using TestSupport;

namespace Server.Persistence.Tests.Connection
{
    /// <summary>Provides the real failure of a database that nobody serves, which cannot be constructed.</summary>
    internal static class UnavailableDatabase
    {
        internal const int ErrorNumber = 2;
        internal const string ConnectionString =
            @"Data Source=np:\\.\pipe\TrickTakingMissionsMissingPipe;Integrated Security=True;" +
            "Connect Timeout=1;ConnectRetryCount=0;Pooling=false";

        internal static SqlException CaptureFailure()
        {
            return ExceptionCapture.Capture<SqlException>(OpenConnection);
        }

        private static void OpenConnection()
        {
            using (var connection = new SqlConnection(ConnectionString))
            {
                connection.Open();
            }
        }
    }
}
