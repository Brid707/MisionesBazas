using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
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
    /// Base ViewModel for the active match board, transporting players and mission settings from the lobby.
    /// </summary>
    public sealed class GameMatchViewModel : ViewModelBase, IDisposable
    {
        private const int DefaultStartingMission = 1;
        private const int DefaultTargetMissions = 50;
        private const int DefaultStartingTrick = 1;
        private const int DefaultTricksPerMission = 9;
        private const int ThreePlayerMatchCount = 3;
        private const int FourPlayerMatchCount = 4;
        private const int BottomSeatIndex = 0;
        private const int LeftSeatIndex = 1;
        private const int ThirdSeatIndex = 2;
        private const int FourthSeatIndex = 3;
        private const string ProgressDisplayFormat = "{0}/{1}";
        private const string LogOpenHowToPlayDialogError = "Error opening HowToPlay dialog from match view.";
        private const string LogLeaveMatchFailed =
            "Failed to notify server when leaving match in LobbyCode={LobbyCode} ({ExceptionType}).";

        private readonly INavigationService _navigationService;
        private readonly IDialogService _dialogService;
        private readonly ILobbySession _lobbySession;
        private readonly INetworkConnectivityMonitor _networkMonitor;
        private readonly ILoggerService _logger;
        private readonly SynchronizationContext _uiContext;
        private readonly int _currentUserId;

        private ILobbyClient _lobbyClient;
        private IProfileImageCache _profileImageCache;
        private int _currentMissionNumber;
        private int _targetMissionCount;
        private int _currentTrickNumber;
        private int _totalTricksCount;
        private LobbyPlayerItemViewModel _bottomPlayer;
        private LobbyPlayerItemViewModel _leftPlayer;
        private LobbyPlayerItemViewModel _topPlayer;
        private LobbyPlayerItemViewModel _rightPlayer;
        private bool _isDisposed;
        private bool _isExitingMatch;

        public GameMatchViewModel(ViewModelUiContext uiServices, ILobbySession lobbySession)
        {
            _navigationService = uiServices.NavigationService;
            _dialogService = uiServices.DialogService;
            _logger = uiServices.Logger;
            _networkMonitor = uiServices.NetworkMonitor;
            _lobbySession = lobbySession;
            _uiContext = SynchronizationContext.Current;
            _currentUserId = uiServices.UserSession.EnsureActiveUserId();

            _currentMissionNumber = DefaultStartingMission;
            _targetMissionCount = DefaultTargetMissions;
            _currentTrickNumber = DefaultStartingTrick;
            _totalTricksCount = DefaultTricksPerMission;

            Players = new ObservableCollection<LobbyPlayerItemViewModel>();
            HowToPlayCommand = new RelayCommand(ExecuteHowToPlay);
            ExitMatchCommand = new AsyncRelayCommand(ExecuteExitMatchAsync, CanExecuteExitMatch);

            LoadTransportedLobbyData();
        }

        public ObservableCollection<LobbyPlayerItemViewModel> Players { get; }

        public int CurrentMissionNumber
        {
            get => _currentMissionNumber;
            set
            {
                if (IsPropertyUpdated(ref _currentMissionNumber, value))
                {
                    OnPropertyChanged(nameof(MissionProgressDisplay));
                }
            }
        }

        public int TargetMissionCount
        {
            get => _targetMissionCount;
            set
            {
                if (IsPropertyUpdated(ref _targetMissionCount, value))
                {
                    OnPropertyChanged(nameof(MissionProgressDisplay));
                }
            }
        }

        public string MissionProgressDisplay => string.Format(CultureInfo.InvariantCulture, ProgressDisplayFormat,
            CurrentMissionNumber, TargetMissionCount);

        public int CurrentTrickNumber
        {
            get => _currentTrickNumber;
            set
            {
                if (IsPropertyUpdated(ref _currentTrickNumber, value))
                {
                    OnPropertyChanged(nameof(TrickProgressDisplay));
                }
            }
        }

        public int TotalTricksCount
        {
            get => _totalTricksCount;
            set
            {
                if (IsPropertyUpdated(ref _totalTricksCount, value))
                {
                    OnPropertyChanged(nameof(TrickProgressDisplay));
                }
            }
        }

        public string TrickProgressDisplay => string.Format(CultureInfo.InvariantCulture, ProgressDisplayFormat,
            CurrentTrickNumber, TotalTricksCount);

        public LobbyPlayerItemViewModel BottomPlayer
        {
            get => _bottomPlayer;
            private set
            {
                if (IsPropertyUpdated(ref _bottomPlayer, value))
                {
                    OnPropertyChanged(nameof(HasBottomPlayer));
                }
            }
        }

        public LobbyPlayerItemViewModel LeftPlayer
        {
            get => _leftPlayer;
            private set
            {
                if (IsPropertyUpdated(ref _leftPlayer, value))
                {
                    OnPropertyChanged(nameof(HasLeftPlayer));
                }
            }
        }

        public LobbyPlayerItemViewModel TopPlayer
        {
            get => _topPlayer;
            private set
            {
                if (IsPropertyUpdated(ref _topPlayer, value))
                {
                    OnPropertyChanged(nameof(HasTopPlayer));
                }
            }
        }

        public LobbyPlayerItemViewModel RightPlayer
        {
            get => _rightPlayer;
            private set
            {
                if (IsPropertyUpdated(ref _rightPlayer, value))
                {
                    OnPropertyChanged(nameof(HasRightPlayer));
                }
            }
        }

        public bool HasBottomPlayer => BottomPlayer != null;

        public bool HasLeftPlayer => LeftPlayer != null;

        public bool HasTopPlayer => TopPlayer != null;

        public bool HasRightPlayer => RightPlayer != null;

        public ICommand HowToPlayCommand { get; }

        public ICommand ExitMatchCommand { get; }

        public MatchBoardViewModel MatchBoard { get; private set; }

        public void ConfigureMatch(ILobbyClient lobbyClient)
        {
            UnsubscribeMatchAndLobbyEvents();
            MatchBoard?.Dispose();
            _lobbyClient = lobbyClient;
            MatchBoardContext context = new MatchBoardContext(_lobbySession.CurrentLobby.LobbyCode, _currentUserId,
                lobbyClient)
            {
                NetworkMonitor = _networkMonitor
            };
            MatchBoard = new MatchBoardViewModel(context, _logger);
            MatchBoard.MatchParticipantsChanged += OnMatchParticipantsChanged;
            MatchBoard.MatchAccessLost += OnMatchAccessLost;
            MatchBoard.ConfigureParticipantNames(Players);
            SubscribeToLobbyEvents();
            OnPropertyChanged(nameof(MatchBoard));
            _ = MatchBoard.SynchronizeMatchAsync();
        }

        public void ConfigureProfileImages(IProfileImageCache profileImageCache)
        {
            _profileImageCache = profileImageCache;

            foreach (LobbyPlayerItemViewModel player in Players)
            {
                player.AttachProfileImage(profileImageCache);
            }
        }

        public void ConfigureCardSkins(IPlayerProfileClient playerProfileClient)
        {
            _ = LoadCardSkinsAsync(playerProfileClient);
        }

        private async Task LoadCardSkinsAsync(IPlayerProfileClient playerProfileClient)
        {
            int[] participantUserIds = Players.Select(player => player.IdUser).ToArray();
            PlayerProfileClientResult result = await playerProfileClient.GetEquippedCardSkinsAsync(participantUserIds);
            if (!_isDisposed && result?.EquippedCardSkins != null)
            {
                foreach (EquippedCardSkin equipped in result.EquippedCardSkins)
                {
                    Players.FirstOrDefault(player => player.IdUser == equipped.ProfileOwnerUserId)?
                        .AssignMatchCardSkin(CardSkinMapper.MapFromIdentifier(equipped.CardSkinId));
                }
            }
        }

        public void Dispose()
        {
            _isDisposed = true;
            UnsubscribeMatchAndLobbyEvents();
            MatchBoard?.Dispose();
            DisposePlayers();
        }

        private void LoadTransportedLobbyData()
        {
            Lobby activeLobby = _lobbySession.CurrentLobby;

            if (activeLobby != null)
            {
                TargetMissionCount = activeLobby.TargetMissionCount > 0
                    ? activeLobby.TargetMissionCount
                    : DefaultTargetMissions;

                if (activeLobby.Players != null && activeLobby.Players.Length > 0)
                {
                    AssignTableSeats(activeLobby.Players);
                }
            }
        }

        private void AssignTableSeats(IList<LobbyPlayer> lobbyPlayers)
        {
            LobbyPlayerItemViewModel[] previousSeats = Players.ToArray();
            DisposePlayers();
            Players.Clear();
            List<LobbyPlayerItemViewModel> orderedItems = new List<LobbyPlayerItemViewModel>();
            int localIndex = FindLocalPlayerIndex(lobbyPlayers);

            for (int offset = 0; offset < lobbyPlayers.Count; offset++)
            {
                LobbyPlayer participant = lobbyPlayers[(localIndex + offset) % lobbyPlayers.Count];

                if (participant != null)
                {
                    LobbyPlayerItemViewModel item = CreatePlayerSeatItem(participant);
                    item.KeepMatchCardSkin(previousSeats.FirstOrDefault(seat => seat.IdUser == item.IdUser));
                    Players.Add(item);
                    orderedItems.Add(item);
                }
            }

            BottomPlayer = orderedItems.ElementAtOrDefault(BottomSeatIndex);
            LeftPlayer = orderedItems.ElementAtOrDefault(LeftSeatIndex);
            TopPlayer = orderedItems.Count == FourPlayerMatchCount
                ? orderedItems.ElementAtOrDefault(ThirdSeatIndex)
                : null;
            RightPlayer = orderedItems.Count == ThreePlayerMatchCount
                ? orderedItems.ElementAtOrDefault(ThirdSeatIndex)
                : orderedItems.ElementAtOrDefault(FourthSeatIndex);
        }

        private int FindLocalPlayerIndex(IList<LobbyPlayer> lobbyPlayers)
        {
            int localIndex = 0;

            for (int index = 0; index < lobbyPlayers.Count; index++)
            {
                if (lobbyPlayers[index] != null && lobbyPlayers[index].IdUser == _currentUserId)
                {
                    localIndex = index;
                    break;
                }
            }

            return localIndex;
        }

        private LobbyPlayerItemViewModel CreatePlayerSeatItem(LobbyPlayer participant)
        {
            var item = new LobbyPlayerItemViewModel(participant.IdUser, participant.Username, participant.IsHost)
            {
                IsCurrentPlayer = participant.IdUser == _currentUserId,
                IsReady = participant.IsReady
            };

            if (_profileImageCache != null)
            {
                item.AttachProfileImage(_profileImageCache);
            }

            return item;
        }

        private void DisposePlayers()
        {
            foreach (LobbyPlayerItemViewModel player in Players)
            {
                player.Dispose();
            }
        }

        private void SubscribeToLobbyEvents()
        {
            _lobbyClient.MatchReturnedToLobby += OnServerMatchReturnedToLobby;
            _lobbyClient.LobbyDisbanded += OnServerLobbyDisbanded;
            _lobbyClient.LobbyStateChanged += OnServerLobbyStateChanged;
            _lobbyClient.ConnectionErrorOccurred += OnLobbyConnectionErrorOccurred;
        }

        private void UnsubscribeMatchAndLobbyEvents()
        {
            if (MatchBoard != null)
            {
                MatchBoard.MatchParticipantsChanged -= OnMatchParticipantsChanged;
                MatchBoard.MatchAccessLost -= OnMatchAccessLost;
            }

            if (_lobbyClient != null)
            {
                _lobbyClient.MatchReturnedToLobby -= OnServerMatchReturnedToLobby;
                _lobbyClient.LobbyDisbanded -= OnServerLobbyDisbanded;
                _lobbyClient.LobbyStateChanged -= OnServerLobbyStateChanged;
                _lobbyClient.ConnectionErrorOccurred -= OnLobbyConnectionErrorOccurred;
            }
        }

        private bool CanExecuteExitMatch()
        {
            return !_isDisposed && !_isExitingMatch;
        }

        private async Task ExecuteExitMatchAsync()
        {
            bool isTerminationConfirmed = MatchBoard != null &&
                (MatchBoard.IsMatchTerminated || MatchBoard.IsLocalConnectionLost);

            if (isTerminationConfirmed || _dialogService.IsConfirmationAccepted(MessageCode.MatchConfirmExit))
            {
                await PerformMatchExitAsync();
            }
        }

        private async Task PerformMatchExitAsync()
        {
            string lobbyCode = _lobbySession.CurrentLobby?.LobbyCode;
            CloseMatchBoard();

            if (!string.IsNullOrWhiteSpace(lobbyCode) && _lobbyClient != null)
            {
                await NotifyServerLeaveSafelyAsync(lobbyCode);
            }

            ReturnToGameMenu(null);
        }

        private void CloseMatchBoard()
        {
            _isExitingMatch = true;
            UnsubscribeMatchAndLobbyEvents();
            MatchBoard?.Dispose();
        }

        private void ReturnToGameMenu(int? informationCode)
        {
            _lobbySession.ClearLobby();

            if (informationCode.HasValue)
            {
                _dialogService.ShowInformation(informationCode.Value);
            }

            _navigationService.NavigateTo(ViewId.GameMenu);
        }

        private void CloseMatchAndReturnToGameMenu(int? informationCode)
        {
            if (CanExecuteExitMatch())
            {
                CloseMatchBoard();
                ReturnToGameMenu(informationCode);
            }
        }

        private async Task NotifyServerLeaveSafelyAsync(string lobbyCode)
        {
            try
            {
                await _lobbyClient.LeaveMatchAsync(lobbyCode, _currentUserId);
            }
            catch (MatchClientException ex)
            {
                _logger.Warning(LogLeaveMatchFailed, lobbyCode, ex.Detail.FailureKind.ToString());
            }
            catch (TimeoutException ex)
            {
                _logger.Warning(LogLeaveMatchFailed, lobbyCode, ex.GetType().Name);
            }
        }

        private void OnServerMatchReturnedToLobby(object sender, MatchReturnedToLobbyEventArgs e)
        {
            DispatchToUiThread(_uiContext, () => HandleMatchReturnedToLobby(e));
        }

        private void HandleMatchReturnedToLobby(MatchReturnedToLobbyEventArgs e)
        {
            if (CanExecuteExitMatch())
            {
                CloseMatchBoard();
                _lobbySession.SetLobby(e.UpdatedLobby);

                int messageCode = e.DepartedUserId != 0
                    ? MessageCode.MatchReturnedToLobbyByDeparture
                    : MessageCode.MatchReturnedToLobbyByVote;
                _dialogService.ShowInformation(messageCode);
                _navigationService.NavigateTo(ViewId.Lobby);
            }
        }

        private void OnServerLobbyDisbanded(object sender, LobbyDisbandedEventArgs e)
        {
            DispatchToUiThread(_uiContext, () => CloseMatchAndReturnToGameMenu(MessageCode.LobbyDisbanded));
        }

        private void OnServerLobbyStateChanged(object sender, LobbyStateChangedEventArgs e)
        {
            DispatchToUiThread(_uiContext, () => _lobbySession.SetLobby(e.ConfirmedLobby));
        }

        private void OnLobbyConnectionErrorOccurred(object sender, ConnectionErrorEventArgs e)
        {
            DispatchToUiThread(_uiContext, () => MatchBoard?.NotifyChannelConnectionLost());
        }

        private void OnMatchAccessLost(object sender, EventArgs e)
        {
            DispatchToUiThread(_uiContext,
                () => CloseMatchAndReturnToGameMenu(MessageCode.MatchDisconnectedTimeout));
        }

        private void OnMatchParticipantsChanged(object sender, MatchParticipantsChangedEventArgs e)
        {
            DispatchToUiThread(_uiContext, () => RealignSeatedParticipants(e.ParticipantUserIds));
        }

        private void RealignSeatedParticipants(int[] activeParticipantUserIds)
        {
            if (!_isDisposed && activeParticipantUserIds != null && activeParticipantUserIds.Length > 0)
            {
                List<LobbyPlayer> remainingPlayers = activeParticipantUserIds
                    .Select(ResolveLobbyPlayer)
                    .Where(player => player != null)
                    .ToList();

                if (remainingPlayers.Count == activeParticipantUserIds.Length)
                {
                    AssignTableSeats(remainingPlayers);
                    MatchBoard?.ConfigureParticipantNames(Players);
                }
            }
        }

        private LobbyPlayer ResolveLobbyPlayer(int participantUserId)
        {
            LobbyPlayer lobbyPlayer = _lobbySession.CurrentLobby?.Players?
                .FirstOrDefault(player => player.IdUser == participantUserId);

            if (lobbyPlayer == null)
            {
                LobbyPlayerItemViewModel existingItem = Players
                    .FirstOrDefault(player => player.IdUser == participantUserId);

                if (existingItem != null)
                {
                    lobbyPlayer = new LobbyPlayer
                    {
                        IdUser = existingItem.IdUser,
                        Username = existingItem.Username,
                        IsHost = existingItem.IsHost,
                        IsReady = existingItem.IsReady
                    };
                }
            }

            return lobbyPlayer;
        }

        private void ExecuteHowToPlay()
        {
            try
            {
                _navigationService.ShowDialog(ViewId.HowToPlayDialog);
            }
            catch (InvalidOperationException ex)
            {
                _logger.Error(ex, LogOpenHowToPlayDialogError);
                _dialogService.ShowError(MessageCode.UnexpectedError);
            }
        }
    }
}
