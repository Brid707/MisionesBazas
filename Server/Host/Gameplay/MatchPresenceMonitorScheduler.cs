using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Application.Models;
using Application.Ports;
using Services.Services;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Host.Gameplay
{
    /// <summary>Periodically monitors match participant presence and triggers grace-period expiration.</summary>
    internal sealed class MatchPresenceMonitorScheduler : IDisposable
    {
        private const int MonitorIntervalMilliseconds = 1000;
        private const string PresenceMonitorFaultTemplate =
            "Match presence monitor scan failed. ExceptionType={ExceptionType}.";

        private readonly IMatchUseCase _matchUseCase;
        private readonly LobbyService _lobbyService;
        private readonly ILoggerService _logger;
        private readonly CancellationTokenSource _shutdown = new CancellationTokenSource();

        private Timer _timer;
        private int _isScanning;
        private int _isDisposed;

        public MatchPresenceMonitorScheduler(IMatchUseCase matchUseCase, LobbyService lobbyService,
            ILoggerService logger)
        {
            _matchUseCase = matchUseCase ?? throw new ArgumentNullException(nameof(matchUseCase));
            _lobbyService = lobbyService ?? throw new ArgumentNullException(nameof(lobbyService));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public void OnHostOpened(object sender, EventArgs eventArgs)
        {
            _timer = new Timer(OnTimerTick, null, MonitorIntervalMilliseconds, MonitorIntervalMilliseconds);
        }

        public void OnHostStopped(object sender, EventArgs eventArgs)
        {
            Dispose();
        }

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _isDisposed, 1) == 0)
            {
                _shutdown.Cancel();
                _timer?.Dispose();
                _shutdown.Dispose();
            }
        }

        private void OnTimerTick(object state)
        {
            if (!_shutdown.IsCancellationRequested && Interlocked.CompareExchange(ref _isScanning, 1, 0) == 0)
            {
                Task presenceScanTask = Task.Run(ScanActiveMatchesPresence);
                presenceScanTask.ContinueWith(OnScanCompleted, TaskScheduler.Default);
            }
        }

        private void ScanActiveMatchesPresence()
        {
            try
            {
                EvaluateActiveMatches();
            }
            finally
            {
                Interlocked.Exchange(ref _isScanning, 0);
            }
        }

        private void EvaluateActiveMatches()
        {
            if (!_shutdown.IsCancellationRequested)
            {
                IReadOnlyList<MatchPresenceEvaluationResult> matchPresenceEvaluations =
                    _matchUseCase.EvaluateActiveMatchPresences();

                foreach (MatchPresenceEvaluationResult matchPresenceEvaluation in matchPresenceEvaluations)
                {
                    if (_shutdown.IsCancellationRequested)
                    {
                        break;
                    }

                    ProcessPresenceEvaluation(matchPresenceEvaluation);
                }
            }
        }

        private void ProcessPresenceEvaluation(MatchPresenceEvaluationResult matchPresenceEvaluation)
        {
            if (matchPresenceEvaluation.HasStateChanged)
            {
                _lobbyService.PublishMatchStateChange(matchPresenceEvaluation.LobbyCode,
                    matchPresenceEvaluation.CommittedMatchStateVersion);
            }

            ExpireDisconnectedParticipants(matchPresenceEvaluation.LobbyCode,
                matchPresenceEvaluation.ExpiredParticipantUserIds);
        }

        private void ExpireDisconnectedParticipants(string lobbyCode, int[] expiredParticipantUserIds)
        {
            if (expiredParticipantUserIds != null)
            {
                foreach (int expiredParticipantUserId in expiredParticipantUserIds)
                {
                    if (_shutdown.IsCancellationRequested)
                    {
                        break;
                    }

                    _lobbyService.ExpireDisconnectedMatchParticipant(lobbyCode, expiredParticipantUserId);
                }
            }
        }

        private void OnScanCompleted(Task scanTask)
        {
            if (scanTask.IsFaulted)
            {
                _logger.Error(PresenceMonitorFaultTemplate, scanTask.Exception.GetBaseException().GetType().Name);
            }
        }
    }
}
