using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity.Core;
using System.Data.SqlClient;
using System.Linq;

using Application.Models;
using Application.Ports;
using Persistence.Entities;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Persistence.Repository
{
    /// <summary>
    /// Persists per-mission experience grants and queries player level rankings from SQL Server.
    /// </summary>
    public sealed class ExperienceRepository : IExperienceRepository
    {
        private const int ConnectionTimeoutSeconds = 4;
        private const int CommandTimeoutSeconds = 5;
        private const int MinimumMissionNumber = 1;
        private const int MaximumMissionNumber = 50;
        private const int MinimumUserId = 1;
        private const int DefaultLevel = 1;
        private const int IdUserOrdinal = 0;
        private const int UsernameOrdinal = 1;
        private const int TotalXpOrdinal = 2;
        private const int LevelOrdinal = 3;
        private const int XpInLevelOrdinal = 4;
        private const int RemainingXpOrdinal = 5;

        private const string GrantExperienceProcedureName = "dbo.usp_Experience_GrantMissionReward";
        private const string GetLeaderboardProcedureName = "dbo.usp_Experience_GetLeaderboard";
        private const string MatchIdParameter = "@MatchId";
        private const string MissionNumberParameter = "@MissionNumber";
        private const string UserIdParameter = "@IdUser";
        private const string MissionXpParameter = "@XPMision";

        private const string GrantFailureTemplate =
            "Experience persistence failed for match {MatchId}, mission {MissionNumber}.";
        private const string ReadLeaderboardFailureTemplate =
            "Leaderboard query failed with {ExceptionType}.";
        private const string ExperiencePersistenceUnavailableMessage =
            "Experience persistence is unavailable.";

        private readonly ILoggerService _logger;

        public ExperienceRepository(ILoggerService logger)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public void GrantMissionExperience(MissionExperienceGrantRequest request)
        {
            ValidateGrantRequest(request);

            int[] orderedRegisteredUserIds = request.EligibleUserIds
                .Where(userId => userId >= MinimumUserId)
                .Distinct()
                .OrderBy(userId => userId)
                .ToArray();

            if (orderedRegisteredUserIds.Length > 0)
            {
                try
                {
                    using (SqlConnection connection = OpenConnection())
                    using (SqlTransaction transaction = connection.BeginTransaction())
                    {
                        foreach (int userId in orderedRegisteredUserIds)
                        {
                            ExecuteGrantForUser(transaction, request, userId);
                        }
                        transaction.Commit();
                    }
                }
                catch (EntityException ex)
                {
                    _logger.Error(ex, GrantFailureTemplate, request.MatchId, request.MissionNumber);
                    throw new InvalidOperationException(ExperiencePersistenceUnavailableMessage, ex);
                }
                catch (SqlException ex)
                {
                    _logger.Error(ex, GrantFailureTemplate, request.MatchId, request.MissionNumber);
                    throw new InvalidOperationException(ExperiencePersistenceUnavailableMessage, ex);
                }
            }
        }

        public IReadOnlyList<PlayerLevelRankingEntry> GetPlayerLeaderboard(int maxEntries)
        {
            if (maxEntries <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxEntries));
            }

            var rankings = new List<PlayerLevelRankingEntry>();
            try
            {
                using (SqlConnection connection = OpenConnection())
                using (SqlCommand command = new SqlCommand(GetLeaderboardProcedureName, connection))
                {
                    command.CommandType = CommandType.StoredProcedure;
                    command.CommandTimeout = CommandTimeoutSeconds;

                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        while (rankings.Count < maxEntries && reader.Read())
                        {
                            rankings.Add(MapRankingEntry(reader));
                        }
                    }
                }
            }
            catch (EntityException ex)
            {
                _logger.Error(ex, ReadLeaderboardFailureTemplate, ex.GetType().Name);
                throw new InvalidOperationException(ExperiencePersistenceUnavailableMessage, ex);
            }
            catch (SqlException ex)
            {
                _logger.Error(ex, ReadLeaderboardFailureTemplate, ex.GetType().Name);
                throw new InvalidOperationException(ExperiencePersistenceUnavailableMessage, ex);
            }

            return rankings.AsReadOnly();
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

        private static SqlConnection OpenConnection()
        {
            string connectionString;
            using (var dbContext = new TrickTakingMissionsBDEntities())
            {
                var builder = new SqlConnectionStringBuilder(dbContext.Database.Connection.ConnectionString)
                {
                    ConnectTimeout = ConnectionTimeoutSeconds,
                    ConnectRetryCount = 0
                };
                connectionString = builder.ConnectionString;
            }

            var connection = new SqlConnection(connectionString);
            try
            {
                connection.Open();
            }
            catch (SqlException)
            {
                connection.Dispose();
                throw;
            }
            return connection;
        }

        private static void ValidateGrantRequest(MissionExperienceGrantRequest request)
        {
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }
            if (request.MatchId == Guid.Empty)
            {
                throw new ArgumentException(nameof(request.MatchId));
            }
            if (request.MissionNumber < MinimumMissionNumber || request.MissionNumber > MaximumMissionNumber)
            {
                throw new ArgumentOutOfRangeException(nameof(request.MissionNumber));
            }
            if (request.XpPerPlayer <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(request.XpPerPlayer));
            }
            if (request.EligibleUserIds == null)
            {
                throw new ArgumentNullException(nameof(request.EligibleUserIds));
            }
        }
    }
}
