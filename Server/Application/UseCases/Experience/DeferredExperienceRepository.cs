using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Application.Models;
using Application.Ports;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Application.UseCases
{
    /// <summary>
    /// Keeps in memory the experience that storage could not save and saves it once storage is available again.
    /// </summary>
    public sealed class DeferredExperienceRepository : IExperienceRepository, IDisposable
    {
        private const int MaximumConcurrentMatches = 128;
        private const int MaximumPlayersPerMatch = 4;
        private const int DeferrableMissionsPerMatch = 20;
        private const int MaximumPendingGrants =
            MaximumConcurrentMatches * MaximumPlayersPerMatch * DeferrableMissionsPerMatch;
        private const int IdleState = 0;
        private const int ReplayingState = 1;
        private const string PendingGrantsReason = "PreviousGrantsPending";
        private const string GrantDeferredMessage =
            "Experience was deferred because previous grants are still pending.";
        private const string GrantDeferredTemplate =
            "Experience deferred for match {MatchId}, mission {MissionNumber}, user {UserId}, XP {Xp}. " +
            "Reason={Reason}.";
        private const string GrantNotDeferredTemplate =
            "Experience lost for match {MatchId}, mission {MissionNumber}, user {UserId}, XP {Xp}: no more grants " +
            "can be deferred.";
        private const string GrantSettledTemplate =
            "Deferred experience processed for match {MatchId}, mission {MissionNumber}, user {UserId}, XP {Xp}.";
        private const string GrantRejectedTemplate =
            "Deferred experience rejected for match {MatchId}, mission {MissionNumber}, user {UserId}, XP {Xp}.";
        private const string PendingGrantsLostTemplate =
            "The server stopped with {PendingGrantCount} deferred experience grants that were not saved.";
        private const string ReplayFaultTemplate = "Deferred experience replay failed. ExceptionType={ExceptionType}.";

        private readonly IExperienceRepository _experienceRepository;
        private readonly IDatabaseRecoveryMonitor _recoveryMonitor;
        private readonly TimeSpan _retryInterval;
        private readonly ILoggerService _logger;
        private readonly object _gate = new object();
        private readonly Queue<MissionExperienceGrantRequest> _pendingGrants =
            new Queue<MissionExperienceGrantRequest>();
        private readonly Timer _retryTimer;
        private int _replayState;
        private bool _isDisposed;

        public DeferredExperienceRepository(DeferredExperienceDependencyContext dependencies, ILoggerService logger)
        {
            _experienceRepository = dependencies.ExperienceRepository;
            _recoveryMonitor = dependencies.DatabaseRecoveryMonitor;
            _retryInterval = dependencies.RetryInterval;
            _logger = logger;
            _retryTimer = new Timer(OnRetryDue, null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
            _recoveryMonitor.DatabaseRecovered += OnDatabaseRecovered;
        }

        public void GrantMissionExperience(MissionExperienceGrantRequest request)
        {
            if (HasPendingGrants())
            {
                DeferGrant(request, PendingGrantsReason);
                throw new InvalidOperationException(GrantDeferredMessage);
            }

            try
            {
                _experienceRepository.GrantMissionExperience(request);
            }
            catch (InvalidOperationException ex)
            {
                DeferGrant(request, ex.GetType().Name);
                throw;
            }
        }

        public IReadOnlyList<PlayerLevelRankingEntry> GetPlayerLeaderboard(int maxEntries)
        {
            return _experienceRepository.GetPlayerLeaderboard(maxEntries);
        }

        public void OnHostStopped(object sender, EventArgs e)
        {
            Dispose();
        }

        public void Dispose()
        {
            int lostGrantCount = 0;
            lock (_gate)
            {
                if (!_isDisposed)
                {
                    _isDisposed = true;
                    _retryTimer.Dispose();
                    lostGrantCount = _pendingGrants.Count;
                }
            }

            _recoveryMonitor.DatabaseRecovered -= OnDatabaseRecovered;
            if (lostGrantCount > 0)
            {
                _logger.Warning(PendingGrantsLostTemplate, lostGrantCount);
            }
        }

        private bool HasPendingGrants()
        {
            lock (_gate)
            {
                return _pendingGrants.Count > 0;
            }
        }

        private void DeferGrant(MissionExperienceGrantRequest request, string reason)
        {
            foreach (int userId in request.EligibleUserIds)
            {
                bool isDeferred;
                lock (_gate)
                {
                    isDeferred = CanDeferGrant();
                    if (isDeferred)
                    {
                        EnqueueGrant(CreatePlayerGrant(request, userId));
                    }
                }

                if (isDeferred)
                {
                    _logger.Warning(GrantDeferredTemplate, request.MatchId, request.MissionNumber, userId,
                        request.XpPerPlayer, reason);
                }
                else
                {
                    _logger.Error(GrantNotDeferredTemplate, request.MatchId, request.MissionNumber, userId,
                        request.XpPerPlayer);
                }
            }
        }

        private bool CanDeferGrant()
        {
            return !_isDisposed && _pendingGrants.Count < MaximumPendingGrants;
        }

        private void EnqueueGrant(MissionExperienceGrantRequest playerGrant)
        {
            if (_pendingGrants.Count == 0)
            {
                _retryTimer.Change(_retryInterval, Timeout.InfiniteTimeSpan);
            }

            _pendingGrants.Enqueue(playerGrant);
        }

        private static MissionExperienceGrantRequest CreatePlayerGrant(MissionExperienceGrantRequest request,
            int userId)
        {
            return new MissionExperienceGrantRequest
            {
                MatchId = request.MatchId,
                MissionNumber = request.MissionNumber,
                XpPerPlayer = request.XpPerPlayer,
                EligibleUserIds = new[] { userId }
            };
        }

        private void OnDatabaseRecovered(object sender, EventArgs e)
        {
            ScheduleReplay(TimeSpan.Zero);
        }

        private void ScheduleReplay(TimeSpan delay)
        {
            lock (_gate)
            {
                if (!_isDisposed && _pendingGrants.Count > 0)
                {
                    _retryTimer.Change(delay, Timeout.InfiniteTimeSpan);
                }
            }
        }

        private void OnRetryDue(object state)
        {
            if (Interlocked.CompareExchange(ref _replayState, ReplayingState, IdleState) == IdleState)
            {
                Task replay = Task.Run(ReplayPendingGrants);
                replay.ContinueWith(OnReplayEnded, TaskScheduler.Default);
            }
        }

        private void ReplayPendingGrants()
        {
            try
            {
                ExperienceReplayStatus replayStatus = ExperienceReplayStatus.Saved;
                MissionExperienceGrantRequest playerGrant = FindNextGrant();
                while (playerGrant != null && replayStatus != ExperienceReplayStatus.StorageUnavailable)
                {
                    replayStatus = ReplayGrant(playerGrant);
                    SettleGrant(playerGrant, replayStatus);
                    playerGrant = FindNextGrant();
                }
            }
            finally
            {
                Interlocked.Exchange(ref _replayState, IdleState);
                ScheduleReplay(_retryInterval);
            }
        }

        private MissionExperienceGrantRequest FindNextGrant()
        {
            lock (_gate)
            {
                return _isDisposed || _pendingGrants.Count == 0 ? null : _pendingGrants.Peek();
            }
        }

        private ExperienceReplayStatus ReplayGrant(MissionExperienceGrantRequest playerGrant)
        {
            ExperienceReplayStatus replayStatus = ExperienceReplayStatus.Saved;
            try
            {
                _experienceRepository.GrantMissionExperience(playerGrant);
            }
            catch (MissionExperienceRejectedException ex)
            {
                _logger.Error(ex, GrantRejectedTemplate, playerGrant.MatchId, playerGrant.MissionNumber,
                    playerGrant.EligibleUserIds.Single(), playerGrant.XpPerPlayer);
                replayStatus = ExperienceReplayStatus.Rejected;
            }
            catch (InvalidOperationException)
            {
                replayStatus = ExperienceReplayStatus.StorageUnavailable;
            }

            return replayStatus;
        }

        private void SettleGrant(MissionExperienceGrantRequest playerGrant, ExperienceReplayStatus replayStatus)
        {
            if (replayStatus == ExperienceReplayStatus.StorageUnavailable)
            {
                MoveNextGrantLast();
            }
            else
            {
                RemoveNextGrant();
            }

            if (replayStatus == ExperienceReplayStatus.Saved)
            {
                _logger.Information(GrantSettledTemplate, playerGrant.MatchId, playerGrant.MissionNumber,
                    playerGrant.EligibleUserIds.Single(), playerGrant.XpPerPlayer);
            }
        }

        private void RemoveNextGrant()
        {
            lock (_gate)
            {
                _pendingGrants.Dequeue();
            }
        }

        private void MoveNextGrantLast()
        {
            lock (_gate)
            {
                _pendingGrants.Enqueue(_pendingGrants.Dequeue());
            }
        }

        private void OnReplayEnded(Task replay)
        {
            if (replay.IsFaulted)
            {
                _logger.Error(ReplayFaultTemplate, replay.Exception.GetBaseException().GetType().Name);
            }
        }
    }
}
