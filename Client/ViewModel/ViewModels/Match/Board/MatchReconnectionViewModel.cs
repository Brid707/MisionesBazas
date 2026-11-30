using System;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using Model.GameServices;
using Model.Services;
using ViewModel.Base;
using ViewModel.Services;

namespace ViewModel.ViewModels
{
    /// <summary>Coordinates local network-loss recovery and peer reconnection countdown overlays.</summary>
    public sealed class MatchReconnectionViewModel : ViewModelBase, IDisposable
    {
        private const int CountdownTickMilliseconds = 1000;
        private const string SecondsDisplayFormat = "{0} s";

        private readonly MatchReconnectionContext _context;
        private readonly INetworkConnectivityMonitor _networkMonitor;
        private readonly Timer _countdownTimer;

        private bool _isLocalConnectionLost;
        private bool _isReconnecting;
        private bool _isWaitingForPeerReconnection;
        private int _remainingGraceSeconds;
        private string _disconnectedPlayersDisplay = string.Empty;
        private bool _isDisposed;

        public MatchReconnectionViewModel(MatchReconnectionContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _networkMonitor = context.NetworkMonitor ?? NetworkConnectivityMonitor.Current;
            RetryReconnectCommand = new AsyncRelayCommand(ExecuteRetryReconnectAsync, CanRetryReconnect);

            _countdownTimer = new Timer(OnCountdownTick, null, Timeout.Infinite, Timeout.Infinite);
            _networkMonitor.NetworkAvailabilityChanged += OnNetworkAvailabilityChanged;

            if (!_networkMonitor.IsNetworkAvailable)
            {
                _isLocalConnectionLost = true;
            }
        }

        public ICommand RetryReconnectCommand { get; }

        public bool IsLocalConnectionLost
        {
            get => _isLocalConnectionLost;
            private set
            {
                if (SetProperty(ref _isLocalConnectionLost, value))
                {
                    OnPropertyChanged(nameof(IsReconnectionOverlayVisible));
                    OnPropertyChanged(nameof(IsWaitingForPeerReconnection));
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public bool IsReconnecting
        {
            get => _isReconnecting;
            private set
            {
                if (SetProperty(ref _isReconnecting, value))
                {
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public bool IsWaitingForPeerReconnection
        {
            get => !_isLocalConnectionLost && _isWaitingForPeerReconnection;
            private set
            {
                if (SetProperty(ref _isWaitingForPeerReconnection, value))
                {
                    OnPropertyChanged(nameof(IsReconnectionOverlayVisible));
                }
            }
        }

        public bool IsReconnectionOverlayVisible => IsLocalConnectionLost || IsWaitingForPeerReconnection;

        public string DisconnectedPlayersDisplay
        {
            get => _disconnectedPlayersDisplay;
            private set => SetProperty(ref _disconnectedPlayersDisplay, value);
        }

        public int RemainingGraceSeconds
        {
            get => _remainingGraceSeconds;
            private set
            {
                if (SetProperty(ref _remainingGraceSeconds, value))
                {
                    OnPropertyChanged(nameof(RemainingGraceSecondsDisplay));
                }
            }
        }

        public string RemainingGraceSecondsDisplay => string.Format(
            CultureInfo.InvariantCulture, SecondsDisplayFormat, RemainingGraceSeconds);

        public void ApplySnapshot(PlayerMatchSnapshot matchSnapshot, bool isDepartureVoteVisible)
        {
            IsLocalConnectionLost = false;
            IsReconnecting = false;

            MatchReconnectionSnapshot reconnectionSnapshot = matchSnapshot?.Reconnection;
            bool shouldWaitForPeer = !isDepartureVoteVisible &&
                reconnectionSnapshot != null &&
                reconnectionSnapshot.IsWaitingForReconnection;

            if (shouldWaitForPeer)
            {
                ApplyPeerReconnectionState(reconnectionSnapshot);
            }
            else
            {
                ClearPeerReconnectionState();
            }
        }

        public void MarkLocalConnectionLost()
        {
            if (!_isDisposed)
            {
                IsReconnecting = false;
                IsLocalConnectionLost = true;
                UpdateCountdownTimer(false);
            }
        }

        public void SetReconnecting(bool isReconnecting)
        {
            if (!_isDisposed)
            {
                IsReconnecting = isReconnecting;
            }
        }

        public void Dispose()
        {
            if (!_isDisposed)
            {
                _isDisposed = true;
                _networkMonitor.NetworkAvailabilityChanged -= OnNetworkAvailabilityChanged;
                _countdownTimer.Dispose();
            }
        }

        private void ApplyPeerReconnectionState(MatchReconnectionSnapshot reconnectionSnapshot)
        {
            int[] disconnectedUserIds = reconnectionSnapshot.DisconnectedUserIds ?? Array.Empty<int>();
            DisconnectedPlayersDisplay = string.Join(", ",
                disconnectedUserIds.Select(ResolveParticipantDisplayName).Where(name => !string.IsNullOrEmpty(name)));
            RemainingGraceSeconds = Math.Max(0, reconnectionSnapshot.RemainingGraceSeconds);
            IsWaitingForPeerReconnection = true;
            UpdateCountdownTimer(true);
        }

        private void ClearPeerReconnectionState()
        {
            DisconnectedPlayersDisplay = string.Empty;
            RemainingGraceSeconds = 0;
            IsWaitingForPeerReconnection = false;
            UpdateCountdownTimer(false);
        }

        private bool CanRetryReconnect()
        {
            return !_isDisposed && IsLocalConnectionLost && !IsReconnecting;
        }

        private async Task ExecuteRetryReconnectAsync()
        {
            if (CanRetryReconnect() && _context.SynchronizeMatchAction != null)
            {
                await _context.SynchronizeMatchAction();
            }
        }

        private string ResolveParticipantDisplayName(int userId)
        {
            string displayName = string.Empty;
            if (_context.ParticipantNameResolver != null)
            {
                displayName = _context.ParticipantNameResolver(userId);
            }

            if (string.IsNullOrWhiteSpace(displayName))
            {
                displayName = userId.ToString(CultureInfo.InvariantCulture);
            }

            return displayName;
        }

        private void UpdateCountdownTimer(bool isActive)
        {
            if (!_isDisposed)
            {
                int intervalMilliseconds = Timeout.Infinite;
                if (isActive)
                {
                    intervalMilliseconds = CountdownTickMilliseconds;
                }

                _countdownTimer.Change(intervalMilliseconds, intervalMilliseconds);
            }
        }

        private void OnCountdownTick(object state)
        {
            if (!_isDisposed)
            {
                DispatchToUiThread(DecrementCountdownOnUi);
            }
        }

        private void DecrementCountdownOnUi()
        {
            if (!_isDisposed && IsWaitingForPeerReconnection && RemainingGraceSeconds > 0)
            {
                RemainingGraceSeconds--;
            }
        }

        private void OnNetworkAvailabilityChanged(object sender, bool isAvailable)
        {
            if (!_isDisposed)
            {
                HandleNetworkAvailabilityChanged(isAvailable);
            }
        }

        private void HandleNetworkAvailabilityChanged(bool isAvailable)
        {
            if (!isAvailable)
            {
                DispatchToUiThread(MarkLocalConnectionLost);
            }
            else if (_context.SynchronizeMatchAction != null)
            {
                DispatchToUiThread(() => _ = _context.SynchronizeMatchAction());
            }
        }

        private void DispatchToUiThread(Action uiAction)
        {
            if (_context.UiContext != null && SynchronizationContext.Current != _context.UiContext)
            {
                _context.UiContext.Post(_ => uiAction(), null);
            }
            else
            {
                uiAction();
            }
        }
    }
}
