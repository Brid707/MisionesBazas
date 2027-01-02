using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using Model.Services;
using Model.Session;
using TrickTakingMissions.Logging.Abstractions.Ports;
using ViewModel.Base;
using ViewModel.Constants;
using ViewModel.Models;
using ViewModel.Services;

namespace ViewModel.ViewModels
{
    /// <summary>
    /// ViewModel for managing interactions and navigation options from the primary game menu.
    /// </summary>
    public sealed class GameMenuViewModel : ViewModelBase, IDisposable
    {
        private const string ProfileOpenFailureTemplate = "Own profile opening failed ({ExceptionType}).";
        private const string LogDialogDisplayError = "Error displaying dialog ViewId={ViewId}.";
        private const string LogSocialAttachFailed =
            "Failed to attach the social connection handler ({ExceptionType}).";
        private const string LogSocialResubscribeFailed =
            "Failed to resubscribe social channel after reconnection ({ExceptionType}).";

        private readonly INavigationService _navigationService;
        private readonly IDialogService _dialogService;
        private readonly ILobbySession _lobbySession;
        private readonly IFriendshipSession _friendshipSession;
        private readonly IUserSession _userSession;
        private readonly ILoggerService _logger;
        private readonly INetworkConnectivityMonitor _networkMonitor;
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
        public GameMenuViewModel(ViewModelUiContext uiServices, ILobbySession lobbySession,
            IFriendshipSession friendshipSession)
        {
            _navigationService = uiServices.NavigationService;
            _dialogService = uiServices.DialogService;
            _lobbySession = lobbySession;
            _friendshipSession = friendshipSession;
            _userSession = uiServices.UserSession;
            _logger = uiServices.Logger;
            _networkMonitor = uiServices.NetworkMonitor;
            _uiContext = SynchronizationContext.Current;
            ProfileCommand = new RelayCommand(ExecuteProfile);
            ScoreBoardCommand = new RelayCommand(ExecuteScoreBoard);
            CreateRoomCommand = new RelayCommand(ExecuteCreateRoom, CanExecuteOnlineAction);
            JoinLobbyCommand = new RelayCommand(ExecuteJoinLobby, CanExecuteOnlineAction);
            HowToPlayCommand = new RelayCommand(ExecuteHowToPlay);
            CardSkinsCommand = new RelayCommand(ExecuteCardSkins);
            SelectLanguageCommand = new RelayCommand(ExecuteSelectLanguage);
            SignOutCommand = new AsyncRelayCommand(ExecuteSignOutAsync);

            Activate();
        }

        public bool IsOffline
        {
            get => _isOffline;
            private set
            {
                if (IsPropertyUpdated(ref _isOffline, value))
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

        public ICommand ProfileCommand { get; }

        public ICommand ScoreBoardCommand { get; }

        public ICommand CreateRoomCommand { get; }

        public ICommand JoinLobbyCommand { get; }

        public ICommand HowToPlayCommand { get; }

        public ICommand CardSkinsCommand { get; }

        public ICommand SelectLanguageCommand { get; }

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
                IsOffline = !_networkMonitor.IsNetworkAvailable;
                _networkMonitor.NetworkAvailabilityChanged += OnNetworkAvailabilityChanged;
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
                _networkMonitor.NetworkAvailabilityChanged -= OnNetworkAvailabilityChanged;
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
                _logger.Warning(LogSocialAttachFailed, ex.GetType().Name);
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
            DispatchToUiThread(_uiContext, () => ApplyNetworkAvailability(isAvailable));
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
            if (_isActive && !_isDisposed && !_networkMonitor.IsNetworkAvailable)
            {
                DispatchToUiThread(_uiContext, () => ApplyNetworkAvailability(false));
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
                    _logger.Warning(LogSocialResubscribeFailed, ex.GetType().Name);
                }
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
            try
            {
                _navigationService.NavigateTo(ViewId.Profile);
            }
            catch (ProfilePresentationException ex)
            {
                _logger.Warning(ProfileOpenFailureTemplate, ex.InnerException?.GetType().Name ?? ex.GetType().Name);
                _dialogService?.ShowError(MessageCode.ProfileOpenUnavailable);
            }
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

        private void ExecuteCardSkins()
        {
            ShowModalDialogSafely(ViewId.CardSkinsDialog, null);
        }

        private void ExecuteSelectLanguage()
        {
            ShowModalDialogSafely(ViewId.SelectLanguageDialog, ReloadMenuInSelectedLanguage);
        }

        private void ReloadMenuInSelectedLanguage()
        {
            _navigationService.NavigateTo(ViewId.GameMenu);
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
                _dialogService?.ShowError(MessageCode.UnexpectedError);
            }
        }

        private async Task ExecuteSignOutAsync()
        {
            UserSessionData currentUser = _userSession.CurrentUser;
            if (!IsOffline && currentUser != null && currentUser.IdUser > 0)
            {
                await _friendshipSession.Client.UnsubscribeSocialEventsAsync(currentUser.IdUser);
            }

            _lobbySession.ClearLobby();
            _friendshipSession.ClearSession();
            _userSession.ClearSession();
            _navigationService.NavigateTo(ViewId.HomeScreen);
        }
    }
}
