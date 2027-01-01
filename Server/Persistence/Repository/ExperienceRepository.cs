using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity.Core;
using System.Data.SqlClient;
using System.Linq;
using Application.Models;
using Application.Ports;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Persistence.Repository
{
    /// <summary>
    /// Persists per-mission experience grants and queries player level rankings from SQL Server.
    /// </summary>
    public sealed class ExperienceRepository : IExperienceRepository
    {
        private const int CommandTimeoutSeconds = 5;
        private const int MinimumUserId = 1;
        private const int DefaultLevel = 1;
        private const int IdUserOrdinal = 0;
        private const int UsernameOrdinal = 1;
        private const int TotalXpOrdinal = 2;
        private const int LevelOrdinal = 3;
        private const int XpInLevelOrdinal = 4;
        private const int RemainingXpOrdinal = 5;
        private const int NoErrorNumber = 0;
        private const int FirstGrantRejectionErrorNumber = 51110;
        private const int LastGrantRejectionErrorNumber = 51115;

        private const string GrantExperienceProcedureName = "dbo.usp_Experience_GrantMissionReward";
        private const string GetLeaderboardProcedureName = "dbo.usp_Experience_GetLeaderboard";
        private const string MatchIdParameter = "@MatchId";
        private const string MissionNumberParameter = "@MissionNumber";
        private const string UserIdParameter = "@IdUser";
        private const string MissionXpParameter = "@MissionXp";

        private const string GrantFailureTemplate =
            "Experience persistence failed for match {MatchId}, mission {MissionNumber}.";
        private const string ReadLeaderboardFailureTemplate =
            "Leaderboard query failed with {ExceptionType}.";
        private const string ExperiencePersistenceUnavailableMessage =
            "Experience persistence is unavailable.";
        private const string ExperienceGrantRejectedMessage = "Experience storage rejected the grant.";

        private readonly ILoggerService _logger;
        private readonly IDatabaseRecoveryMonitor _recoveryMonitor;
        private readonly Func<SqlConnection> _openConnection;

        public ExperienceRepository(ILoggerService logger, IDatabaseRecoveryMonitor recoveryMonitor)
            : this(logger, recoveryMonitor, () => PersistenceSqlConnection.OpenBounded(recoveryMonitor))
        {
        }

        internal ExperienceRepository(ILoggerService logger, IDatabaseRecoveryMonitor recoveryMonitor,
            Func<SqlConnection> openConnection)
        {
            _logger = logger;
            _recoveryMonitor = recoveryMonitor;
            _openConnection = openConnection;
        }

        public void GrantMissionExperience(MissionExperienceGrantRequest request)
        {
            int[] orderedRegisteredUserIds = request.EligibleUserIds
                .Where(userId => userId >= MinimumUserId)
                .Distinct()
                .OrderBy(userId => userId)
                .ToArray();

            if (orderedRegisteredUserIds.Length > 0)
            {
                try
                {
                    ExecuteGrantBatch(request, orderedRegisteredUserIds);
                }
                catch (EntityException ex)
                {
                    _logger.Error(ex, GrantFailureTemplate, request.MatchId, request.MissionNumber);
                    throw TranslateFailure(ex, NoErrorNumber);
                }
                catch (SqlException ex)
                {
                    _logger.Error(ex, GrantFailureTemplate, request.MatchId, request.MissionNumber);
                    throw TranslateFailure(ex, ex.Number);
                }
            }
        }

        public IReadOnlyList<PlayerLevelRankingEntry> GetPlayerLeaderboard(int maxEntries)
        {
            IReadOnlyList<PlayerLevelRankingEntry> rankings;
            try
            {
                rankings = ReadLeaderboardEntries(maxEntries);
            }
            catch (EntityException ex)
            {
                _logger.Error(ex, ReadLeaderboardFailureTemplate, ex.GetType().Name);
                throw TranslateFailure(ex, NoErrorNumber);
            }
            catch (SqlException ex)
            {
                _logger.Error(ex, ReadLeaderboardFailureTemplate, ex.GetType().Name);
                throw TranslateFailure(ex, ex.Number);
            }

            return rankings;
        }

        internal static bool IsGrantRejection(int errorNumber)
        {
            return errorNumber >= FirstGrantRejectionErrorNumber && errorNumber <= LastGrantRejectionErrorNumber;
        }

        private InvalidOperationException TranslateFailure(Exception failure, int errorNumber)
        {
            _recoveryMonitor.ReportFailure(failure);
            InvalidOperationException translatedFailure;
            if (IsGrantRejection(errorNumber))
            {
                translatedFailure = new MissionExperienceRejectedException(ExperienceGrantRejectedMessage, failure);
            }
            else
            {
                translatedFailure = new InvalidOperationException(ExperiencePersistenceUnavailableMessage, failure);
            }

            return translatedFailure;
        }

        private void ExecuteGrantBatch(MissionExperienceGrantRequest request, int[] orderedRegisteredUserIds)
        {
            using (SqlConnection connection = _openConnection())
            using (SqlTransaction transaction = connection.BeginTransaction())
            {
                foreach (int userId in orderedRegisteredUserIds)
                {
                    ExecuteGrantForUser(transaction, request, userId);
                }

                transaction.Commit();
            }
        }

        private static void ExecuteGrantForUser(SqlTransaction transaction, MissionExperienceGrantRequest request,
            int userId)
        {
            using (SqlCommand command = new SqlCommand(GrantExperienceProcedureName,
                transaction.Connection, transaction))
            {
                command.CommandType = CommandType.StoredProcedure;
                command.CommandTimeout = CommandTimeoutSeconds;
                command.Parameters.Add(MatchIdParameter, SqlDbType.UniqueIdentifier).Value = request.MatchId;
                command.Parameters.Add(MissionNumberParameter, SqlDbType.TinyInt).Value =
                    (byte)request.MissionNumber;
                command.Parameters.Add(UserIdParameter, SqlDbType.Int).Value = userId;
                command.Parameters.Add(MissionXpParameter, SqlDbType.Int).Value = request.XpPerPlayer;
                command.ExecuteNonQuery();
            }
        }

        private IReadOnlyList<PlayerLevelRankingEntry> ReadLeaderboardEntries(int maxEntries)
        {
            List<PlayerLevelRankingEntry> rankings;
            using (SqlConnection connection = _openConnection())
            using (SqlCommand command = new SqlCommand(GetLeaderboardProcedureName, connection))
            {
                command.CommandType = CommandType.StoredProcedure;
                command.CommandTimeout = CommandTimeoutSeconds;
                rankings = ReadRankingRows(command, maxEntries);
            }

            return rankings.AsReadOnly();
        }

        private static List<PlayerLevelRankingEntry> ReadRankingRows(SqlCommand command, int maxEntries)
        {
            var rankings = new List<PlayerLevelRankingEntry>();
            using (SqlDataReader reader = command.ExecuteReader())
            {
                while (rankings.Count < maxEntries && reader.Read())
                {
                    rankings.Add(MapRankingEntry(reader));
                }
            }

            return rankings;
        }

        private static PlayerLevelRankingEntry MapRankingEntry(SqlDataReader reader)
        {
            long rawLevel = reader.IsDBNull(LevelOrdinal) ? DefaultLevel : reader.GetInt64(LevelOrdinal);
            int level = rawLevel > int.MaxValue ? int.MaxValue : (int)rawLevel;

            return new PlayerLevelRankingEntry
            {
                IdUser = reader.GetInt32(IdUserOrdinal),
                Username = reader.GetString(UsernameOrdinal),
                TotalXp = reader.IsDBNull(TotalXpOrdinal) ? 0L : reader.GetInt64(TotalXpOrdinal),
                Level = level,
                XpInLevel = reader.IsDBNull(XpInLevelOrdinal) ? 0L : reader.GetInt64(XpInLevelOrdinal),
                RemainingXp = reader.IsDBNull(RemainingXpOrdinal) ? 0L : reader.GetInt64(RemainingXpOrdinal)
            };
        }
    }
}
