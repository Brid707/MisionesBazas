using System;
using System.Data.Entity.Core;
using System.Data.Entity.Infrastructure;
using System.Data.SqlClient;
using Application.Models;
using Application.Ports;
using Persistence.Entities;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Persistence.Repository
{
    internal sealed class PlayerProfileDatabaseAccess
    {
        private const int ConnectionTimeoutSeconds = 4;
        private const int CommandTimeoutSeconds = 5;
        private const string DatabaseUnavailableMessage = "Profile persistence is unavailable.";
        private const string DatabaseFailureTemplate = "Profile persistence failed with {ExceptionType}.";

        private readonly ILoggerService _logger;
        private readonly IDatabaseRecoveryMonitor _recoveryMonitor;
        private readonly Func<TrickTakingMissionsBDEntities> _createContext;

        internal PlayerProfileDatabaseAccess(ILoggerService logger, IDatabaseRecoveryMonitor recoveryMonitor,
            Func<TrickTakingMissionsBDEntities> createContext)
        {
            _logger = logger;
            _recoveryMonitor = recoveryMonitor;
            _createContext = createContext;
        }

        internal T Execute<T>(Func<TrickTakingMissionsBDEntities, T> profileOperation)
        {
            T profileResult;
            try
            {
                using (TrickTakingMissionsBDEntities context = _createContext())
                {
                    var sqlConnection = new SqlConnectionStringBuilder(context.Database.Connection.ConnectionString)
                    {
                        ConnectTimeout = ConnectionTimeoutSeconds,
                        ConnectRetryCount = 0
                    };
                    context.Database.Connection.ConnectionString = sqlConnection.ConnectionString;
                    context.Database.CommandTimeout = CommandTimeoutSeconds;
                    profileResult = profileOperation(context);
                }
            }
            catch (EntityException ex)
            {
                throw TranslateDatabaseFailure(ex);
            }
            catch (DbUpdateException ex)
            {
                throw TranslateDatabaseFailure(ex);
            }
            catch (SqlException ex)
            {
                throw TranslateDatabaseFailure(ex);
            }
            catch (System.Configuration.ConfigurationErrorsException ex)
            {
                throw TranslateDatabaseFailure(ex);
            }
            catch (ArgumentException ex)
            {
                throw TranslateDatabaseFailure(ex);
            }
            catch (InvalidOperationException ex)
            {
                throw TranslateDatabaseFailure(ex);
            }
            return profileResult;
        }

        private PlayerProfileUnavailableException TranslateDatabaseFailure(Exception failure)
        {
            _logger.Error(failure, DatabaseFailureTemplate, failure.GetType().Name);
            _recoveryMonitor.ReportFailure(failure);
            return new PlayerProfileUnavailableException(DatabaseUnavailableMessage, failure);
        }
    }
}
