using System;
using System.Diagnostics;
using System.Globalization;
using System.Threading;
using Model.GameServices;
using ViewModel.Base;

namespace ViewModel.ViewModels
{
    public sealed class MatchTransitionViewModel : ViewModelBase, IDisposable
    {
        private const int CountdownTickIntervalMilliseconds = 250;
        private const int DefaultAttemptNumber = 1;
        private const double MillisecondsPerSecond = 1000.0;
        private const string MissionProgressFormat = "{0}/{1}";
        private const string TransitionStatusPrefix = "MissionTransition_Status_";
        private const string TransitionConnectionUnavailableKey = "MissionTransition_Status_ConnectionUnavailable";
        private const string TransitionAwaitingServerKey = "MissionTransition_Status_AwaitingServer";
        private const string TransitionAdvanceCountingDownKey = "MissionTransition_Status_AdvanceCountingDown";

        private readonly Timer _missionTransitionCountdownTimer;
        private readonly SynchronizationContext _uiContext;
        private long _missionTransitionSnapshotTimestamp;
        private int _missionTransitionRemainingMilliseconds;
        private MissionTransitionSnapshot _currentTransition;
        private int? _currentMissionNumber;
        private bool _isMatchConnected;
        private bool _isDisposed;

        public MatchTransitionViewModel(SynchronizationContext uiContext)
        {
            _uiContext = uiContext;
            _missionTransitionCountdownTimer = new Timer(OnMissionTransitionCountdownTick, null, TimeSpan.Zero,
                TimeSpan.FromMilliseconds(CountdownTickIntervalMilliseconds));
        }

        public int CurrentMissionAttemptNumber => _currentTransition?.AttemptNumber ?? DefaultAttemptNumber;

        public string MissionProgressDisplay => _currentTransition == null
            ? string.Empty
            : string.Format(CultureInfo.InvariantCulture, MissionProgressFormat,
                _currentMissionNumber,
                _currentTransition.TargetMissionCount);

        public bool IsCampaignCompleted => _currentTransition?.Status ==
            MissionTransitionStatus.CampaignCompleted;

        public bool IsMissionTransitionVisible => _currentTransition != null &&
            _currentTransition.Status != MissionTransitionStatus.Inactive;

        public int MissionTransitionRemainingSeconds
        {
            get
            {
                double elapsedMilliseconds = (Stopwatch.GetTimestamp() - _missionTransitionSnapshotTimestamp) *
                    MillisecondsPerSecond / Stopwatch.Frequency;
                return (int)Math.Ceiling(Math.Max(0,
                    _missionTransitionRemainingMilliseconds - elapsedMilliseconds) / MillisecondsPerSecond);
            }
        }

        public bool HasMissionTransitionCountdown => _isMatchConnected && MissionTransitionRemainingSeconds > 0 &&
            (_currentTransition?.Status == MissionTransitionStatus.CountingDown ||
                _currentTransition?.Status == MissionTransitionStatus.PreparationFailed);

        public string MissionTransitionStatusResourceKey
        {
            get
            {
                MissionTransitionStatus status = _currentTransition?.Status ??
                    MissionTransitionStatus.Inactive;
                string resourceKey = TransitionStatusPrefix + status;
                if (!_isMatchConnected)
                {
                    resourceKey = TransitionConnectionUnavailableKey;
                }
                else if ((status == MissionTransitionStatus.CountingDown ||
                    status == MissionTransitionStatus.PreparationFailed) && MissionTransitionRemainingSeconds == 0)
                {
                    resourceKey = TransitionAwaitingServerKey;
                }
                else if (status == MissionTransitionStatus.CountingDown &&
                    _currentTransition?.Kind == MissionTransitionKind.AdvanceToNextMission)
                {
                    resourceKey = TransitionAdvanceCountingDownKey;
                }
                return resourceKey;
            }
        }

        public void ApplyTransitionSnapshot(MissionTransitionSnapshot transitionSnapshot, int? missionNumber,
            bool isMatchConnected)
        {
            _currentTransition = transitionSnapshot;
            _currentMissionNumber = missionNumber;
            _isMatchConnected = isMatchConnected;
            _missionTransitionRemainingMilliseconds = Math.Max(0, transitionSnapshot?.RemainingDelayMilliseconds ?? 0);
            _missionTransitionSnapshotTimestamp = Stopwatch.GetTimestamp();
            NotifyMissionTransitionProperties();
        }

        private void OnMissionTransitionCountdownTick(object timerState)
        {
            if (!_isDisposed && IsMissionTransitionVisible && _uiContext != null)
            {
                _uiContext.Post(_ => NotifyMissionTransitionProperties(), null);
            }
        }

        public void NotifyMissionTransitionProperties()
        {
            OnPropertyChanged(nameof(IsMissionTransitionVisible));
            OnPropertyChanged(nameof(IsCampaignCompleted));
            OnPropertyChanged(nameof(MissionProgressDisplay));
            OnPropertyChanged(nameof(CurrentMissionAttemptNumber));
            OnPropertyChanged(nameof(MissionTransitionRemainingSeconds));
            OnPropertyChanged(nameof(HasMissionTransitionCountdown));
            OnPropertyChanged(nameof(MissionTransitionStatusResourceKey));
        }

        public void Dispose()
        {
            _isDisposed = true;
            _missionTransitionCountdownTimer.Dispose();
        }
    }
}
