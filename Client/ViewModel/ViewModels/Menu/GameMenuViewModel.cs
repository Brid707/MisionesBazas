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
            _isOffline = !NetworkConnectivityMonitor.Current.IsNetworkAvailable;

            LoadCurrentUsername();

            ProfileCommand = new RelayCommand(ExecuteProfile);
            ScoreBoardCommand = new RelayCommand(ExecuteScoreBoard);
            CreateRoomCommand = new RelayCommand(ExecuteCreateRoom, CanExecuteOnlineAction);
            JoinLobbyCommand = new RelayCommand(ExecuteJoinLobby, CanExecuteOnlineAction);
            HowToPlayCommand = new RelayCommand(ExecuteHowToPlay);
            SignOutCommand = new AsyncRelayCommand(ExecuteSignOutAsync);

            NetworkConnectivityMonitor.Current.NetworkAvailabilityChanged += OnNetworkAvailabilityChanged;
            AttachSocialConnectionHandler();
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
            CurrentPlayerProfileImage?.Dispose();
            CurrentPlayerProfileImage = new ProfileImageViewModel(_userSession.EnsureActiveUserId(),
                profileImageCache);
            OnPropertyChanged(nameof(CurrentPlayerProfileImage));
        }

        public void Dispose()
        {
            if (!_isDisposed)
            {
                _isDisposed = true;
                NetworkConnectivityMonitor.Current.NetworkAvailabilityChanged -= OnNetworkAvailabilityChanged;
                DetachSocialConnectionHandler();
                CurrentPlayerProfileImage?.Dispose();
            }
        }

        private bool CanExecuteOnlineAction()
        {
            return !_isDisposed && !IsOffline;
        }

        private void AttachSocialConnectionHandler()
        {
            try
            {
                _friendshipSession.Client.ConnectionErrorOccurred += OnSocialConnectionErrorOccurred;
            }
            catch (InvalidOperationException ex)
            {
                _logger.Warning(LogSocialResubscribeFailed + " ({ExceptionType})", ex.GetType().Name);
            }
        }

        private void DetachSocialConnectionHandler()
        {
            try
            {
                _friendshipSession.Client.ConnectionErrorOccurred -= OnSocialConnectionErrorOccurred;
            }
            catch (InvalidOperationException)
            {
                // Ignore if FriendshipSession logging was not configured.
            }
        }

        private void OnNetworkAvailabilityChanged(object sender, bool isAvailable)
        {
            if (_isDisposed)
            {
                return;
            }

            DispatchToUiThread(() =>
            {
                IsOffline = !isAvailable;
                if (isAvailable)
                {
                    _ = ResubscribeSocialEventsAsync();
                }
            });
        }

        private void OnSocialConnectionErrorOccurred(object sender, ConnectionErrorEventArgs e)
        {
            if (!_isDisposed && !NetworkConnectivityMonitor.Current.IsNetworkAvailable)
            {
                DispatchToUiThread(() => IsOffline = true);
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
