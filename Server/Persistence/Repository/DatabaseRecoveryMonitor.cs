using System;
using System.Data.SqlClient;
using System.Threading;
using System.Threading.Tasks;
using Application.Ports;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Persistence.Repository
{
    /// <summary>
    /// Probes the database only during an outage and discards the pools that keep replaying its failure.
    /// </summary>
    public sealed class DatabaseRecoveryMonitor : IDatabaseRecoveryMonitor, IDisposable
    {
        private const int DefaultProbeIntervalSeconds = 2;
        private const int ConnectionFailureMinimumSeverity = 20;
        private const int TimeoutErrorNumber = -2;
        private const int DatabaseUnavailableErrorNumber = 4060;
        private const int IdleState = 0;
        private const int ProbingState = 1;
        private const string OutageDetectedTemplate =
            "Database connection lost. Probing for recovery every {ProbeIntervalSeconds} seconds.";
        private const string ProbeRejectedTemplate =
            "Database is still unavailable. ErrorNumber={ErrorNumber}.";
        private const string DatabaseRecoveredTemplate =
            "Database connection recovered. Connection pools were cleared.";
        private const string ProbingFaultTemplate =
            "Database recovery probing failed. ExceptionType={ExceptionType}.";

        private readonly Action _probeConnection;
        private readonly Action _clearConnectionPools;
        private readonly TimeSpan _probeInterval;
        private readonly ILoggerService _logger;
        private readonly CancellationTokenSource _shutdown = new CancellationTokenSource();
        private readonly CancellationToken _shutdownToken;
        private int _probingState;
        private int? _lastProbeErrorNumber;

        public DatabaseRecoveryMonitor(ILoggerService logger)
            : this(new DatabaseRecoveryDependencyContext
            {
                ProbeConnection = PersistenceSqlConnection.ProbeConnection,
                ClearConnectionPools = SqlConnection.ClearAllPools,
                ProbeInterval = TimeSpan.FromSeconds(DefaultProbeIntervalSeconds)
            }, logger)
        {
        }

        internal DatabaseRecoveryMonitor(DatabaseRecoveryDependencyContext dependencies, ILoggerService logger)
        {
            _probeConnection = dependencies.ProbeConnection;
            _clearConnectionPools = dependencies.ClearConnectionPools;
            _probeInterval = dependencies.ProbeInterval;
            _logger = logger;
            _shutdownToken = _shutdown.Token;
        }

        public event EventHandler DatabaseRecovered;

        public void ReportFailure(Exception failure)
        {
            if (IsConnectionFailure(failure) && !_shutdownToken.IsCancellationRequested &&
                Interlocked.CompareExchange(ref _probingState, ProbingState, IdleState) == IdleState)
            {
                _logger.Warning(OutageDetectedTemplate, _probeInterval.TotalSeconds);
                Task recoveryTask = Task.Run(RestoreConnectionsAsync);
                recoveryTask.ContinueWith(OnProbingEnded, TaskScheduler.Default);
            }
        }

        public void Dispose()
        {
            if (!_shutdownToken.IsCancellationRequested)
            {
                _shutdown.Cancel();
                _shutdown.Dispose();
            }
        }

        internal static bool IsConnectionError(int errorNumber, int severity)
        {
            return severity >= ConnectionFailureMinimumSeverity || errorNumber == TimeoutErrorNumber ||
                errorNumber == DatabaseUnavailableErrorNumber;
        }

        private static bool IsConnectionFailure(Exception failure)
        {
            Exception cause = failure;
            while (cause != null && !(cause is SqlException))
            {
                cause = cause.InnerException;
            }

            return cause is SqlException sqlFailure && IsConnectionError(sqlFailure.Number, sqlFailure.Class);
        }

        private async Task RestoreConnectionsAsync()
        {
            try
            {
                await WaitUntilReachableAsync();
            }
            finally
            {
                // Released before clearing so a failure reported meanwhile starts a new probe instead of being lost.
                Interlocked.Exchange(ref _probingState, IdleState);
            }

            _clearConnectionPools();
            _logger.Information(DatabaseRecoveredTemplate);
            DatabaseRecovered?.Invoke(this, EventArgs.Empty);
        }

        private async Task WaitUntilReachableAsync()
        {
            _lastProbeErrorNumber = null;
            bool isReachable = false;
            while (!isReachable)
            {
                await Task.Delay(_probeInterval, _shutdownToken);
                isReachable = IsDatabaseReachable();
            }

            _shutdownToken.ThrowIfCancellationRequested();
        }

        private bool IsDatabaseReachable()
        {
            bool isReachable = false;
            try
            {
                _probeConnection();
                isReachable = true;
            }
            catch (SqlException ex)
            {
                RecordProbeRejection(ex.Number);
            }

            return isReachable;
        }

        private void RecordProbeRejection(int errorNumber)
        {
            // Every probe of an outage repeats the same error; only a different cause adds information.
            if (_lastProbeErrorNumber != errorNumber)
            {
                _lastProbeErrorNumber = errorNumber;
                _logger.Warning(ProbeRejectedTemplate, errorNumber);
            }
        }

        private void OnProbingEnded(Task recoveryTask)
        {
            if (recoveryTask.IsFaulted)
            {
                _logger.Error(ProbingFaultTemplate, recoveryTask.Exception.GetBaseException().GetType().Name);
            }
        }
    }
}
