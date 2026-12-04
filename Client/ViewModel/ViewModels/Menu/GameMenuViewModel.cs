using System;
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
    /// ViewModel for managing interactions and navigation options from the primary game menu.
    /// </summary>
    public sealed class GameMenuViewModel : ViewModelBase, IDisposable
    {
        private const string LogDialogDisplayError = "Error displaying dialog ViewId={ViewId}.";
        private const string LogSocialResubscribeFailed = "Failed to resubscribe social channel after reconnection.";

        private readonly INavigationService _navigationService;
        private readonly ILobbySession _lobbySession;
        private readonly IFriendshipSession _friendshipSession;
        private readonly IUserSession _userSession;
        private readonly ILoggerService _logger;
        private readonly SynchronizationContext _uiContext;
        private string _username;
        private bool _isOffline;
        private bool _isDisposed;
        private bool _isActive;
        private IProfileImageCache _profileImageCache;
        private IFriendshipClient _socialClient;

        /// <summary>
        /// Initializes a new instance of the <see cref="GameMenuViewModel"/> class.
        /// </summary>
        /// <param name="uiServices">Grouped navigation, dialog, session and logging services.</param>
        /// <param name="lobbySession">The active lobby state shared across the lobby flow.</param>
        /// <param name="friendshipSession">The active social friendship session.</param>
        public GameMenuViewModel(ViewModelUiServices uiServices, ILobbySession lobbySession,
            IFriendshipSession friendshipSession)
        {
            _navigationService = uiServices.NavigationService;
            _lobbySession = lobbySession;
            _friendshipSession = friendshipSession;
            _userSession = uiServices.UserSession;
            _logger = uiServices.Logger;
            _uiContext = SynchronizationContext.Current;
            ProfileCommand = new RelayCommand(ExecuteProfile);
            ScoreBoardCommand = new RelayCommand(ExecuteScoreBoard);
            CreateRoomCommand = new RelayCommand(ExecuteCreateRoom, CanExecuteOnlineAction);
            JoinLobbyCommand = new RelayCommand(ExecuteJoinLobby, CanExecuteOnlineAction);
            HowToPlayCommand = new RelayCommand(ExecuteHowToPlay);
            SignOutCommand = new AsyncRelayCommand(ExecuteSignOutAsync);

            Activate();
        }

        public bool IsOffline
        {
            get => _isOffline;
            private set
            {
                if (SetProperty(ref _isOffline, value))
                {
                    NotifyAllCommandsCanExecuteChanged();
                }
            }
        }

        /// <summary>
        /// Gets or sets the display username of the currently active player.
        /// </summary>
        public string Username
        {
            get => _username;
            set => SetProperty(ref _username, value);
        }

        /// <summary>
        /// Gets the command that navigates to the user's profile view.
        /// </summary>
        public ICommand ProfileCommand { get; }

        /// <summary>
        /// Gets the command that presents the scoreboard and leaderboard modal dialog.
        /// </summary>
        public ICommand ScoreBoardCommand { get; }

        /// <summary>
        /// Gets the command that displays game settings and creates a match lobby.
        /// </summary>
        public ICommand CreateRoomCommand { get; }

        /// <summary>
        /// Gets the command that prompts for a game code to join an existing lobby.
        /// </summary>
        public ICommand JoinLobbyCommand { get; }

        /// <summary>
        /// Gets the command that displays the game rules and guide dialog.
        /// </summary>
        public ICommand HowToPlayCommand { get; }

        /// <summary>
        /// Gets the command that clears the active user session and returns to the home screen.
        /// </summary>
        public ICommand SignOutCommand { get; }

        public ProfileImageViewModel CurrentPlayerProfileImage { get; private set; }

        public void ConfigureProfileImages(IProfileImageCache profileImageCache)
        {
            if (!_isDisposed)
            {
                _profileImageCache = profileImageCache;
                RefreshProfileImage();
            }
        }

        /// <summary>Restores observers when a cached menu page becomes visible again.</summary>
        public void Activate()
        {
            if (!_isDisposed && !_isActive)
            {
                _isActive = true;
                LoadCurrentUsername();
                IsOffline = !NetworkConnectivityMonitor.Current.IsNetworkAvailable;
                NetworkConnectivityMonitor.Current.NetworkAvailabilityChanged += OnNetworkAvailabilityChanged;
                AttachSocialConnectionHandler();
                RefreshProfileImage();
                NotifyAllCommandsCanExecuteChanged();
            }
        }

        /// <summary>Releases observers while preserving the menu for navigation back.</summary>
        public void Deactivate()
        {
            if (_isActive)
            {
                _isActive = false;
                NetworkConnectivityMonitor.Current.NetworkAvailabilityChanged -= OnNetworkAvailabilityChanged;
                DetachSocialConnectionHandler();
                RefreshProfileImage();
                NotifyAllCommandsCanExecuteChanged();
            }
        }

        public void Dispose()
        {
            if (!_isDisposed)
            {
                _isDisposed = true;
                Deactivate();
                _profileImageCache = null;
            }
        }

        private void RefreshProfileImage()
        {
            CurrentPlayerProfileImage?.Dispose();
            CurrentPlayerProfileImage = null;
            if (_isActive && !_isDisposed && _profileImageCache != null && _userSession.CurrentUser != null)
            {
                CurrentPlayerProfileImage = new ProfileImageViewModel(_userSession.EnsureActiveUserId(),
                    _profileImageCache);
            }
            OnPropertyChanged(nameof(CurrentPlayerProfileImage));
        }

        private bool CanExecuteOnlineAction()
        {
            return _isActive && !_isDisposed && !IsOffline;
        }

        private void AttachSocialConnectionHandler()
        {
            try
            {
                _socialClient = _friendshipSession.Client;
                _socialClient.ConnectionErrorOccurred += OnSocialConnectionErrorOccurred;
            }
            catch (InvalidOperationException ex)
            {
                _logger.Warning(LogSocialResubscribeFailed + " ({ExceptionType})", ex.GetType().Name);
            }
        }

        private void DetachSocialConnectionHandler()
        {
            if (_socialClient != null)
            {
                _socialClient.ConnectionErrorOccurred -= OnSocialConnectionErrorOccurred;
                _socialClient = null;
            }
        }

        private void OnNetworkAvailabilityChanged(object sender, bool isAvailable)
        {
            DispatchToUiThread(() => ApplyNetworkAvailability(isAvailable));
        }

        private void ApplyNetworkAvailability(bool isAvailable)
        {
            if (_isActive && !_isDisposed)
            {
                IsOffline = !isAvailable;
                if (isAvailable)
                {
                    _ = ResubscribeSocialEventsAsync();
                }
            }
        }

        private void OnSocialConnectionErrorOccurred(object sender, ConnectionErrorEventArgs e)
        {
            if (_isActive && !_isDisposed && !NetworkConnectivityMonitor.Current.IsNetworkAvailable)
            {
                DispatchToUiThread(() => ApplyNetworkAvailability(false));
            }
        }

        private async Task ResubscribeSocialEventsAsync()
        {
            UserSessionData currentUser = _userSession.CurrentUser;
            if (currentUser != null && currentUser.IdUser > 0)
            {
                try
                {
                    await _friendshipSession.Client.SubscribeSocialEventsAsync(currentUser.IdUser);
                }
                catch (InvalidOperationException ex)
                {
                    _logger.Warning(LogSocialResubscribeFailed + " ({ExceptionType})", ex.GetType().Name);
                }
            }
        }

        private void DispatchToUiThread(Action uiAction)
        {
            if (_uiContext != null && SynchronizationContext.Current != _uiContext)
            {
                _uiContext.Post(_ => uiAction(), null);
            }
            else
            {
                uiAction();
            }
        }

        private void LoadCurrentUsername()
        {
            UserSessionData currentUser = _userSession.CurrentUser;
            if (currentUser != null && !string.IsNullOrWhiteSpace(currentUser.Username))
            {
                Username = currentUser.Username;
            }
            else
            {
                Username = string.Empty;
            }
        }

        private void ExecuteProfile()
        {
            _navigationService.NavigateTo(ViewId.Profile);
        }

        private void ExecuteScoreBoard()
        {
            ShowModalDialogSafely(ViewId.ScoreBoardDialog, null);
        }

        private void ExecuteCreateRoom()
        {
            _lobbySession.ClearLobby();
            ShowModalDialogSafely(ViewId.GameSettingsDialog, NavigateToActiveLobbyIfPresent);
        }

        private void ExecuteJoinLobby()
        {
            _lobbySession.ClearLobby();
            ShowModalDialogSafely(ViewId.EnterGameCodeDialog, NavigateToActiveLobbyIfPresent);
        }

        private void ExecuteHowToPlay()
        {
            ShowModalDialogSafely(ViewId.HowToPlayDialog, null);
        }

        private void NavigateToActiveLobbyIfPresent()
        {
            if (_lobbySession.HasActiveLobby)
            {
                _navigationService.NavigateTo(ViewId.Lobby);
            }
        }

        private void ShowModalDialogSafely(int dialogViewId, Action onDialogCompleted)
        {
            try
            {
                _navigationService.ShowDialog(dialogViewId);
                onDialogCompleted?.Invoke();
            }
            catch (InvalidOperationException ex)
            {
                _logger.Error(ex, LogDialogDisplayError, dialogViewId);
            }
        }

        private async Task ExecuteSignOutAsync()
        {
            UserSessionData currentUser = _userSession.CurrentUser;
            if (!IsOffline && currentUser != null && currentUser.IdUser > 0)
            {
                await _friendshipSession.Client.UnsubscribeSocialEventsAsync(currentUser.IdUser);
            }

            _friendshipSession.ClearSession();
            _userSession.ClearSession();
            _navigationService.NavigateTo(ViewId.HomeScreen);
        }
    }
}
