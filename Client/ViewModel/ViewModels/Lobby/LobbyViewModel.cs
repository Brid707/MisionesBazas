using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using Model.Services;
using Model.Session;
using TrickTakingMissions.Logging.Abstractions.Ports;
using ViewModel.Base;
using ViewModel.Constants;
using ViewModel.Services;

namespace ViewModel.ViewModels
{
    /// <summary>
    /// ViewModel for managing room state, live participant list, player readiness, and navigation from the lobby.
    /// It stays subscribed while the player belongs to the room, even when another page is shown.
    /// </summary>
    public sealed class LobbyViewModel : ViewModelBase, IDisposable
    {
        private const byte WaitingLobbyStatus = 1;
        private const int MinimumPlayersToStart = 3;
        private const string PlayerKickedReason = "Player was kicked by the host.";
        private const string ConnectionLostReason = "ConnectionLost";
        private const string DefaultMissionsTarget = "5";
        private const string LogLobbyConnectionFailure =
            "Lobby connection failure detected for LobbyCode={LobbyCode}.";
        private const string LogCurrentPlayerKicked =
            "Local participant UserId={UserId} was kicked from LobbyCode={LobbyCode}.";
        private const string LogCurrentPlayerExpired =
            "Local participant UserId={UserId} was removed from LobbyCode={LobbyCode} after losing the connection.";
        private const string LogLobbyDisbanded = "LobbyCode={LobbyCode} was disbanded by server (Reason={Reason}).";
        private const string LogOpenSettingsDialogError = "Error opening lobby settings dialog.";

        private readonly INavigationService _navigationService;
        private readonly IDialogService _dialogService;
        private readonly ILoggerService _logger;
        private readonly ILobbySession _lobbySession;
        private readonly ILobbyClient _lobbyClient;
        private readonly INetworkConnectivityMonitor _networkMonitor;
        private readonly SynchronizationContext _uiSyncContext;
        private readonly int _currentUserId;

        private string _missionsTarget;
        private string _lobbyCode;
        private bool _isReady;
        private IProfileImageCache _profileImageCache;
        private bool _isDisposed;
        private long _lastAppliedLobbyVersion;
        private bool _hasLobbyConnectionFailure;
        private bool _hasLobbyStartFailure;
        private bool _hasLobbyHostChanged;
        private string _currentLobbyHostUsername;
        private int _lastConfirmedHostUserId;

        public LobbyViewModel(ViewModelUiContext uiServices, ILobbySession lobbySession,
            IChatModerationPresenter chatModerationPresenter)
        {
            _navigationService = uiServices.NavigationService;
            PlayerProfiles = uiServices.PlayerProfiles;
            _dialogService = uiServices.DialogService;
            _logger = uiServices.Logger;
            _networkMonitor = uiServices.NetworkMonitor;
            _lobbySession = lobbySession;
            _lobbyClient = lobbySession.Client;
            _uiSyncContext = SynchronizationContext.Current;
            _currentUserId = uiServices.UserSession.EnsureActiveUserId();

            _missionsTarget = DefaultMissionsTarget;
            _lobbyCode = string.Empty;
            _isReady = false;
            Players = new ObservableCollection<LobbyPlayerItemViewModel>();
            Players.CollectionChanged += OnLobbyParticipantsChanged;

            BackCommand = new AsyncRelayCommand(ExecuteBackAsync);
            ProfileCommand = new RelayCommand(ExecuteProfile);
            SettingsCommand = new RelayCommand(ExecuteSettings, CanEditLobbySettings);
            StartGameCommand = new AsyncRelayCommand(ExecuteStartGameAsync, CanStartGame);
            ToggleReadyCommand = new AsyncRelayCommand(ExecuteToggleReadyAsync);

            ViewModelNavigationLogging chatNavigationLogging = new ViewModelNavigationLogging(_navigationService,
                _logger)
            {
                UserSession = uiServices.UserSession
            };
            Chat = new LobbyChatViewModel(chatNavigationLogging, lobbySession, chatModerationPresenter);
            LoadInitialLobbyState();
            SubscribeToLobbyEvents();
            _lobbySession.LobbyCleared += OnLobbyCleared;
            _networkMonitor.NetworkAvailabilityChanged += OnNetworkAvailabilityChanged;

            if (!_networkMonitor.IsNetworkAvailable)
            {
                DispatchToUiThread(_uiSyncContext, MarkLobbyConnectionFailure);
            }
        }

        public PlayerProfileCommandGroup PlayerProfiles { get; }

        public bool CanEditCurrentLobby => _lobbySession.CurrentLobby?.HostUserId == _currentUserId &&
            !_hasLobbyConnectionFailure;

        public bool CanStartCurrentLobby => CanEditCurrentLobby &&
            _lobbySession.CurrentLobby?.Status == WaitingLobbyStatus &&
            Players.Count >= MinimumPlayersToStart &&
            Players.All(participant => participant.IsReady || participant.IsHost);

        public bool HasLobbyConnectionFailure
        {
            get => _hasLobbyConnectionFailure;
            private set => SetProperty(ref _hasLobbyConnectionFailure, value);
        }

        public bool HasLobbyStartFailure
        {
            get => _hasLobbyStartFailure;
            private set => SetProperty(ref _hasLobbyStartFailure, value);
        }

        public bool HasLobbyHostChanged
        {
            get => _hasLobbyHostChanged;
            private set => SetProperty(ref _hasLobbyHostChanged, value);
        }

        public string CurrentLobbyHostUsername
        {
            get => _currentLobbyHostUsername;
            private set => SetProperty(ref _currentLobbyHostUsername, value);
        }

        public int MaximumLobbyPlayerCount => _lobbySession.CurrentLobby?.PlayerLimit ?? 0;

        public ProfileImageViewModel CurrentPlayerProfileImage { get; private set; }

        public LobbyChatViewModel Chat { get; }

        public ObservableCollection<LobbyPlayerItemViewModel> Players { get; }

        public IEnumerable<int> VacantLobbyPlayerSlots => Enumerable.Range(0,
            Math.Max(0, (_lobbySession.CurrentLobby?.PlayerLimit ?? 0) - Players.Count));

        public string MissionsTarget
        {
            get => _missionsTarget;
            set => SetProperty(ref _missionsTarget, value);
        }

        public string LobbyCode
        {
            get => _lobbyCode;
            set => SetProperty(ref _lobbyCode, value);
        }

        public bool IsReady
        {
            get => _isReady;
            set => SetProperty(ref _isReady, value);
        }

        public ICommand BackCommand { get; }

        public ICommand ProfileCommand { get; }

        public ICommand SettingsCommand { get; }

        public ICommand StartGameCommand { get; }

        public ICommand ToggleReadyCommand { get; }

        public void ConfigureProfileImages(IProfileImageCache profileImageCache)
        {
            _profileImageCache = profileImageCache;
            CurrentPlayerProfileImage?.Dispose();
            CurrentPlayerProfileImage = new ProfileImageViewModel(_currentUserId, profileImageCache);
            OnPropertyChanged(nameof(CurrentPlayerProfileImage));
            Chat.ConfigureProfileImages(profileImageCache);
            foreach (LobbyPlayerItemViewModel player in Players)
            {
                player.AttachProfileImage(profileImageCache);
            }
        }

        public void Dispose()
        {
            _isDisposed = true;
            _lobbySession.LobbyCleared -= OnLobbyCleared;
            _networkMonitor.NetworkAvailabilityChanged -= OnNetworkAvailabilityChanged;
            Players.CollectionChanged -= OnLobbyParticipantsChanged;
            UnsubscribeFromLobbyEvents();
            Chat.Dispose();
            CurrentPlayerProfileImage?.Dispose();
            foreach (LobbyPlayerItemViewModel player in Players)
            {
                player.Dispose();
            }
        }

        private void OnLobbyCleared(object sender, EventArgs e)
        {
            Dispose();
        }

        private void OnLobbyParticipantsChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            OnPropertyChanged(nameof(VacantLobbyPlayerSlots));
        }

        private void LoadInitialLobbyState()
        {
            ApplyConfirmedLobbyState(_lobbySession.CurrentLobby);
        }

        private void OnServerLobbyStateChanged(object sender, LobbyStateChangedEventArgs e)
        {
            DispatchToUiThread(_uiSyncContext, () => ApplyConfirmedLobbyState(e.ConfirmedLobby));
        }

        private void ApplyConfirmedLobbyState(Lobby confirmedLobby)
        {
            if (!_isDisposed && confirmedLobby != null && confirmedLobby.StateVersion >= _lastAppliedLobbyVersion)
            {
                HasLobbyHostChanged = _lastConfirmedHostUserId != 0 &&
                    _lastConfirmedHostUserId != confirmedLobby.HostUserId;
                _lastConfirmedHostUserId = confirmedLobby.HostUserId;
                _lastAppliedLobbyVersion = confirmedLobby.StateVersion;
                _lobbySession.SetLobby(confirmedLobby);
                LobbyCode = confirmedLobby.LobbyCode;
                MissionsTarget = confirmedLobby.TargetMissionCount.ToString(CultureInfo.InvariantCulture);
                SynchronizeLobbyPlayers(confirmedLobby);
                CurrentLobbyHostUsername = Players.FirstOrDefault(participant => participant.IsHost)?.Username;
                OnPropertyChanged(nameof(MaximumLobbyPlayerCount));
                OnPropertyChanged(nameof(VacantLobbyPlayerSlots));
                OnPropertyChanged(nameof(CanEditCurrentLobby));
                OnPropertyChanged(nameof(CanStartCurrentLobby));
                NotifyAllCommandsCanExecuteChanged();
            }
        }

        private void SynchronizeLobbyPlayers(Lobby confirmedLobby)
        {
            foreach (LobbyPlayerItemViewModel player in Players)
            {
                player.Dispose();
            }
            Players.Clear();
            foreach (LobbyPlayer participant in confirmedLobby.Players)
            {
                AddOrUpdateParticipantItem(participant);
            }
        }

        private void OnNetworkAvailabilityChanged(object sender, bool isAvailable)
        {
            if (!isAvailable && !_isDisposed)
            {
                DispatchToUiThread(_uiSyncContext, MarkLobbyConnectionFailure);
            }
        }

        private void OnLobbyConnectionFailed(object sender, ConnectionErrorEventArgs e)
        {
            DispatchToUiThread(_uiSyncContext, MarkLobbyConnectionFailure);
        }

        private void MarkLobbyConnectionFailure()
        {
            if (!_isDisposed)
            {
                _isDisposed = true;
                _logger.Error(LogLobbyConnectionFailure, _lobbyCode);
                HasLobbyConnectionFailure = true;
                _networkMonitor.NetworkAvailabilityChanged -= OnNetworkAvailabilityChanged;
                UnsubscribeFromLobbyEvents();
                _lobbySession.ClearLobby();
                _dialogService.ShowError(MessageCode.LobbyConnectionLost);
                _navigationService.NavigateTo(ViewId.GameMenu);
            }
        }

        private bool CanEditLobbySettings()
        {
            return CanEditCurrentLobby;
        }

        private bool CanStartGame()
        {
            return CanStartCurrentLobby;
        }

        private void SubscribeToLobbyEvents()
        {
            ILobbyClient client = _lobbyClient;
            client.PlayerLeft += OnServerPlayerLeft;
            client.LobbyStateChanged += OnServerLobbyStateChanged;
            client.ConnectionErrorOccurred += OnLobbyConnectionFailed;
            client.LobbyDisbanded += OnServerLobbyDisbanded;
            client.GameStarted += OnServerGameStarted;
        }

        private void UnsubscribeFromLobbyEvents()
        {
            ILobbyClient client = _lobbyClient;
            client.PlayerLeft -= OnServerPlayerLeft;
            client.LobbyStateChanged -= OnServerLobbyStateChanged;
            client.ConnectionErrorOccurred -= OnLobbyConnectionFailed;
            client.LobbyDisbanded -= OnServerLobbyDisbanded;
            client.GameStarted -= OnServerGameStarted;
        }

        private void OnServerGameStarted(object sender, GameStartedEventArgs e)
        {
            DispatchToUiThread(_uiSyncContext, HandleGameStarted);
        }

        private void HandleGameStarted()
        {
            if (!_isDisposed)
            {
                SyncSessionLobbyPlayers();
                Dispose();
                _navigationService.NavigateTo(ViewId.GameMatch);
            }
        }

        private void OnServerPlayerLeft(object sender, PlayerLeftEventArgs e)
        {
            if (e.ParticipantUserId == _currentUserId)
            {
                DispatchToUiThread(_uiSyncContext, () => HandleCurrentPlayerRemoval(e.DepartureReason));
            }
        }

        private void HandleCurrentPlayerRemoval(string departureReason)
        {
            if (departureReason == PlayerKickedReason)
            {
                HandleCurrentPlayerKick();
            }
            else if (departureReason == ConnectionLostReason)
            {
                HandleCurrentPlayerExpiration();
            }
        }

        private void HandleCurrentPlayerKick()
        {
            if (!_isDisposed)
            {
                _logger.Warning(LogCurrentPlayerKicked, _currentUserId, _lobbyCode);
                ReturnRemovedPlayerToMenu(MessageCode.LobbyKickedNotice);
            }
        }

        private void HandleCurrentPlayerExpiration()
        {
            if (!_isDisposed)
            {
                _logger.Warning(LogCurrentPlayerExpired, _currentUserId, _lobbyCode);
                ReturnRemovedPlayerToMenu(MessageCode.MatchDisconnectedTimeout);
            }
        }

        private void ReturnRemovedPlayerToMenu(int informationCode)
        {
            UnsubscribeFromLobbyEvents();
            _lobbySession.ClearLobby();
            _dialogService.ShowInformation(informationCode);
            _navigationService.NavigateTo(ViewId.GameMenu);
        }

        private bool CanKickLobbyPlayer(int targetUserId)
        {
            return !_isDisposed && CanEditCurrentLobby && targetUserId != _currentUserId &&
                _lobbySession.CurrentLobby?.Status == WaitingLobbyStatus &&
                Players.Any(participant => participant.IdUser == targetUserId && !participant.IsHost);
        }

        private async Task KickLobbyPlayerAsync(int targetUserId)
        {
            if (CanKickLobbyPlayer(targetUserId) &&
                _dialogService.IsConfirmationAccepted(MessageCode.LobbyConfirmKickPlayer))
            {
                await _lobbyClient.KickPlayerAsync(_lobbyCode, _currentUserId, targetUserId);
            }
        }

        private void OnServerLobbyDisbanded(object sender, LobbyDisbandedEventArgs e)
        {
            DispatchToUiThread(_uiSyncContext, () => HandleLobbyDisbanded(e.Reason));
        }

        private void HandleLobbyDisbanded(string reason)
        {
            if (!_isDisposed)
            {
                _logger.Information(LogLobbyDisbanded, _lobbyCode, reason);
                UnsubscribeFromLobbyEvents();
                _lobbySession.ClearLobby();
                _dialogService.ShowWarning(MessageCode.LobbyDisbanded);
                _navigationService.NavigateTo(ViewId.GameMenu);
            }
        }

        private void AddOrUpdateParticipantItem(LobbyPlayer participant)
        {
            LobbyPlayerItemViewModel existing = Players.FirstOrDefault(item => item.IdUser == participant.IdUser);
            bool isLocalPlayer = participant.IdUser == _currentUserId;

            if (existing == null)
            {
                LobbyPlayerItemViewModel newItem = new LobbyPlayerItemViewModel(participant.IdUser,
                    participant.Username, participant.IsHost)
                {
                    CanBeKickedByCurrentHost = CanEditCurrentLobby && !isLocalPlayer && !participant.IsHost &&
                        _lobbySession.CurrentLobby?.Status == WaitingLobbyStatus,
                    KickPlayerCommand = new AsyncRelayCommand(
                        () => KickLobbyPlayerAsync(participant.IdUser),
                        () => CanKickLobbyPlayer(participant.IdUser)),
                    IsCurrentPlayer = isLocalPlayer,
                    IsReady = participant.IsReady
                };
                if (_profileImageCache != null)
                {
                    newItem.AttachProfileImage(_profileImageCache);
                }
                Players.Add(newItem);
            }
            else
            {
                existing.IsReady = participant.IsReady;
            }

            if (isLocalPlayer)
            {
                IsReady = participant.IsReady;
            }

            SyncSessionLobbyPlayers();
        }

        private void RemoveParticipantItem(int userId)
        {
            LobbyPlayerItemViewModel existing = Players.FirstOrDefault(item => item.IdUser == userId);
            if (existing != null)
            {
                existing.Dispose();
                Players.Remove(existing);
                SyncSessionLobbyPlayers();
            }
        }

        private void SyncSessionLobbyPlayers()
        {
            Lobby activeLobby = _lobbySession.CurrentLobby;
            if (activeLobby != null)
            {
                LobbyPlayer[] updatedPlayers = new LobbyPlayer[Players.Count];
                for (int index = 0; index < Players.Count; index++)
                {
                    LobbyPlayerItemViewModel item = Players[index];
                    updatedPlayers[index] = new LobbyPlayer
                    {
                        IdUser = item.IdUser,
                        Username = item.Username,
                        IsHost = item.IsHost,
                        IsReady = item.IsReady
                    };
                }

                activeLobby.Players = updatedPlayers;
            }
        }

        private void UpdateParticipantReadyState(int userId, bool isReady)
        {
            LobbyPlayerItemViewModel existing = Players.FirstOrDefault(item => item.IdUser == userId);
            if (existing != null)
            {
                existing.IsReady = isReady;
            }

            if (userId == _currentUserId)
            {
                IsReady = isReady;
            }

            OnPropertyChanged(nameof(CanStartCurrentLobby));
            NotifyAllCommandsCanExecuteChanged();
        }

        private async Task ExecuteBackAsync()
        {
            UnsubscribeFromLobbyEvents();
            string codeToLeave = _lobbyCode;

            if (!string.IsNullOrWhiteSpace(codeToLeave))
            {
                await _lobbyClient.LeaveLobbyAsync(codeToLeave, _currentUserId);
            }

            _lobbySession.ClearLobby();
            _navigationService.NavigateTo(ViewId.GameMenu);
        }

        private void ExecuteProfile()
        {
            _navigationService.NavigateTo(ViewId.Profile);
        }

        private void ExecuteSettings()
        {
            try
            {
                _navigationService.ShowDialog(ViewId.GameSettingsDialog);
            }
            catch (InvalidOperationException ex)
            {
                _logger.Error(ex, LogOpenSettingsDialogError);
                _dialogService.ShowError(MessageCode.UnexpectedError);
            }
        }

        private async Task ExecuteStartGameAsync()
        {
            if (CanStartGame() && !string.IsNullOrWhiteSpace(_lobbyCode))
            {
                HasLobbyStartFailure = false;
                bool isStartConfirmed = await _lobbyClient.IsGameStartedFromLobbyAsync(_lobbyCode, _currentUserId);
                if (!_isDisposed)
                {
                    HasLobbyStartFailure = !isStartConfirmed;
                    if (!isStartConfirmed)
                    {
                        _dialogService.ShowWarning(MessageCode.LobbyStartFailed);
                    }
                }
            }
        }

        private async Task ExecuteToggleReadyAsync()
        {
            bool isNextReadyState = !IsReady;
            UpdateParticipantReadyState(_currentUserId, isNextReadyState);

            if (!string.IsNullOrWhiteSpace(_lobbyCode))
            {
                await _lobbyClient.SetPlayerReadyStatusAsync(_lobbyCode, _currentUserId, isNextReadyState);
            }
        }
    }
}
