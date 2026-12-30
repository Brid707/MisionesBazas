using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using Model.IFriendShipService;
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
    /// ViewModel for managing social interactions, friend lists, real-time status updates, and game invitations.
    /// </summary>
    public sealed class FriendsViewModel : ViewModelBase, IDisposable
    {
        private const string LogLoadFriendsUnavailable =
            "Could not load friends list for UserId={UserId}: server returned null.";
        private const string LogOpenFriendRequestsDialogError = "Error opening friend requests dialog.";
        private const string LogDeleteFriendUnavailable =
            "Could not remove FriendUserId={FriendUserId}: service unavailable.";
        private const string LogDeleteFriendRejected =
            "Removing FriendUserId={FriendUserId} failed with FailureReason={FailureReason}.";
        private const string LogJoinInvitedLobbyUnavailable =
            "Could not join LobbyCode={LobbyCode}: service unavailable.";
        private const string LogJoinInvitedLobbyRejected =
            "Joining LobbyCode={LobbyCode} failed with FailureReason={FailureReason}.";
        private const string LogAuthorizeReentryUnavailable =
            "Could not authorize reentry to LobbyCode={LobbyCode} for TargetUserId={TargetUserId}: unavailable.";
        private const string LogAuthorizeReentryRejected =
            "Authorizing reentry to LobbyCode={LobbyCode} for TargetUserId={TargetUserId} failed with " +
            "FailureReason={FailureReason}.";

        private readonly INavigationService _navigationService;
        private readonly IDialogService _dialogService;
        private readonly ILoggerService _logger;
        private readonly AccountAvailabilitySubscription _accountAvailability;
        private IFriendshipClient _socialClient;
        private readonly IFriendshipSession _friendshipSession;
        private readonly ILobbySession _lobbySession;
        private readonly IUserSession _userSession;
        private readonly SynchronizationContext _uiSyncContext;
        private readonly List<FriendItemViewModel> _allFriends;

        private bool _isInLobby;
        private bool _isFilteringOnlineOnly;

        /// <summary>
        /// Initializes a new instance of the <see cref="FriendsViewModel"/> class with explicit dependencies.
        /// </summary>
        /// <param name="uiServices">Grouped navigation, dialog, session and logging services.</param>
        /// <param name="friendshipSession">Active social session providing friendship channels.</param>
        /// <param name="lobbySession">Active lobby session used when dispatching match invitations.</param>
        public FriendsViewModel(ViewModelUiContext uiServices, IFriendshipSession friendshipSession,
            ILobbySession lobbySession)
        {
            _navigationService = uiServices.NavigationService;
            PlayerProfiles = uiServices.PlayerProfiles;
            _dialogService = uiServices.DialogService;
            _logger = uiServices.Logger;
            _userSession = uiServices.UserSession;
            _friendshipSession = friendshipSession;
            _lobbySession = lobbySession;
            _uiSyncContext = SynchronizationContext.Current;

            _allFriends = new List<FriendItemViewModel>();
            Friends = new ObservableCollection<FriendItemViewModel>();
            GameInvitations = new ObservableCollection<GameInvitationItemViewModel>();
            _accountAvailability = new AccountAvailabilitySubscription(friendshipSession,
                new AccountAvailabilityHandlerContext
                {
                    InvalidateAccount = RemoveDeletedAccount,
                    RefreshAsync = InitializeSocialStateAsync
                }, _logger);
            _isInLobby = false;
            _isFilteringOnlineOnly = false;

            OpenManageFriendRequestsCommand = new AsyncRelayCommand(ExecuteOpenManageFriendRequestsAsync,
                CanUseSocialFeatures);
            AddFriendCommand = new RelayCommand(ExecuteAddFriend, CanUseSocialFeatures);

            DeleteFriendCommand = new AsyncRelayCommand(ExecuteDeleteFriendAsync);
            InviteFriendCommand = new AsyncRelayCommand(ExecuteInviteFriendAsync);
            AcceptGameInvitationCommand = new AsyncRelayCommand(ExecuteAcceptGameInvitationAsync);
            RejectGameInvitationCommand = new RelayCommand(ExecuteRejectGameInvitation);
            FilterFriendsCommand = new AsyncRelayCommand(ExecuteFilterFriendsAsync);

            SubscribeToSocialEvents();
            _ = InitializeSocialStateAsync();
        }

        public PlayerProfileCommandGroup PlayerProfiles { get; }

        public ObservableCollection<FriendItemViewModel> Friends { get; }

        public ObservableCollection<GameInvitationItemViewModel> GameInvitations { get; }

        /// <summary>
        /// Gets or sets a value indicating whether the friends bar is hosted inside an active match lobby.
        /// </summary>
        public bool IsInLobby
        {
            get => _isInLobby;
            set => SetProperty(ref _isInLobby, value);
        }

        public ICommand OpenManageFriendRequestsCommand { get; }

        public ICommand AddFriendCommand { get; }

        /// <summary>
        /// Gets the command that navigates to a selected user profile.
        /// </summary>
        public ICommand ViewProfileCommand => PlayerProfiles.OpenByUserIdCommand;

        public ICommand DeleteFriendCommand { get; }

        public ICommand InviteFriendCommand { get; }

        public ICommand AcceptGameInvitationCommand { get; }

        public ICommand RejectGameInvitationCommand { get; }

        public ICommand FilterFriendsCommand { get; }

        private async Task InitializeSocialStateAsync()
        {
            int currentUserId = _userSession.GetAuthenticatedUserId();

            if (IsValidUserId(currentUserId))
            {
                await _friendshipSession.Client.SubscribeSocialEventsAsync(currentUserId);
                await LoadFriendsListAsync();
            }
        }

        private async Task LoadFriendsListAsync()
        {
            int currentUserId = _userSession.GetAuthenticatedUserId();

            if (IsValidUserId(currentUserId))
            {
                IList<Friend> friendsFromServer = await
                    _friendshipSession.Client.GetFriendsListByUserIdAsync(currentUserId);
                PopulateFriendsList(friendsFromServer, currentUserId);
                ApplyFriendsFilter();
            }
        }

        private void PopulateFriendsList(IList<Friend> friendsFromServer, int currentUserId)
        {
            _allFriends.Clear();

            if (friendsFromServer != null)
            {
                foreach (Friend friend in friendsFromServer)
                {
                    if (friend != null && !_accountAvailability.IsAccountDeleted(friend.UserId))
                    {
                        FriendItemViewModel item = new FriendItemViewModel(friend.UserId, friend.Username,
                            friend.IsOnline);
                        _allFriends.Add(item);
                    }
                }
            }
            else
            {
                _logger.Warning(LogLoadFriendsUnavailable, currentUserId);
                _dialogService?.ShowError(MessageCode.ConnectionFailed);
            }
        }

        private void ApplyFriendsFilter()
        {
            Friends.Clear();

            foreach (FriendItemViewModel friendItem in _allFriends)
            {
                bool shouldInclude = !_isFilteringOnlineOnly || friendItem.IsOnline;
                if (shouldInclude)
                {
                    Friends.Add(friendItem);
                }
            }
        }

        private void SubscribeToSocialEvents()
        {
            IFriendshipClient client = _friendshipSession.Client;
            _socialClient = client;
            client.FriendStatusChanged -= OnServerFriendStatusChanged;
            client.FriendStatusChanged += OnServerFriendStatusChanged;
            client.FriendRemoved -= OnServerFriendRemoved;
            client.FriendRemoved += OnServerFriendRemoved;
            client.GameInvitationReceived -= OnServerGameInvitationReceived;
            client.GameInvitationReceived += OnServerGameInvitationReceived;
            _friendshipSession.FriendsListChanged -= OnSessionFriendsListChanged;
            _friendshipSession.FriendsListChanged += OnSessionFriendsListChanged;
        }

        private void OnSessionFriendsListChanged(object sender, EventArgs e)
        {
            _ = LoadFriendsListAsync();
        }

        private void OnServerFriendStatusChanged(object sender, FriendStatusChangedEventArgs e)
        {
            FriendItemViewModel statusSnapshot = new FriendItemViewModel(e.FriendUserId, string.Empty, e.IsOnline);

            if (_uiSyncContext != null && SynchronizationContext.Current != _uiSyncContext)
            {
                _uiSyncContext.Post(ApplyFriendStatusUpdateCallback, statusSnapshot);
            }
            else
            {
                ApplyFriendStatusUpdate(statusSnapshot.UserId, statusSnapshot.IsOnline);
            }
        }

        private void ApplyFriendStatusUpdateCallback(object stateObject)
        {
            if (stateObject is FriendItemViewModel statusSnapshot)
            {
                ApplyFriendStatusUpdate(statusSnapshot.UserId, statusSnapshot.IsOnline);
            }
        }

        private void ApplyFriendStatusUpdate(int friendUserId, bool isOnline)
        {
            FriendItemViewModel matchingFriend = FindFriendById(friendUserId);

            if (matchingFriend != null)
            {
                matchingFriend.IsOnline = isOnline;
                if (_isFilteringOnlineOnly)
                {
                    ApplyFriendsFilter();
                }
            }
            else
            {
                _ = LoadFriendsListAsync();
            }
        }

        private void RemoveDeletedAccount(int accountUserId)
        {
            RemoveFriendFromList(accountUserId);
            foreach (GameInvitationItemViewModel invitation in GameInvitations.Where(invitation =>
                invitation.SenderUserId == accountUserId).ToArray())
            {
                GameInvitations.Remove(invitation);
            }
        }

        private void OnServerFriendRemoved(object sender, FriendRemovedEventArgs e)
        {
            int friendUserId = e.RemovedByUserId;
            if (_uiSyncContext != null && SynchronizationContext.Current != _uiSyncContext)
            {
                _uiSyncContext.Post(RemoveFriendFromListCallback, friendUserId);
            }
            else
            {
                RemoveFriendFromList(friendUserId);
            }
        }

        private void RemoveFriendFromListCallback(object stateObject)
        {
            if (stateObject is int friendUserId)
            {
                RemoveFriendFromList(friendUserId);
            }
        }

        private void RemoveFriendFromList(int friendUserId)
        {
            FriendItemViewModel matchingFriend = FindFriendById(friendUserId);

            if (matchingFriend != null)
            {
                _allFriends.Remove(matchingFriend);
                Friends.Remove(matchingFriend);
            }
        }

        private void OnServerGameInvitationReceived(object sender, GameInvitationReceivedEventArgs e)
        {
            GameInvitation gameInvitation = e.Invitation;
            if (gameInvitation != null)
            {
                GameInvitationItemViewModel invitationItem = new GameInvitationItemViewModel(new GameInvitationDetail
                {
                    SenderUserId = gameInvitation.SenderUserId,
                    SenderUsername = gameInvitation.SenderUsername,
                    LobbyCode = gameInvitation.LobbyCode,
                    TargetMissionCount = gameInvitation.TargetMissionCount,
                    CurrentPlayerCount = gameInvitation.CurrentPlayerCount,
                    PlayerLimit = gameInvitation.PlayerLimit
                });

                if (_uiSyncContext != null && SynchronizationContext.Current != _uiSyncContext)
                {
                    _uiSyncContext.Post(AddGameInvitationCallback, invitationItem);
                }
                else
                {
                    AddOrReplaceGameInvitation(invitationItem);
                }
            }
        }

        private void AddGameInvitationCallback(object stateObject)
        {
            if (stateObject is GameInvitationItemViewModel invitationItem)
            {
                AddOrReplaceGameInvitation(invitationItem);
            }
        }

        private void AddOrReplaceGameInvitation(GameInvitationItemViewModel newInvitation)
        {
            GameInvitationItemViewModel existing = null;

            foreach (GameInvitationItemViewModel item in GameInvitations)
            {
                if (item.SenderUserId == newInvitation.SenderUserId &&
                    string.Equals(item.LobbyCode, newInvitation.LobbyCode, StringComparison.OrdinalIgnoreCase))
                {
                    existing = item;
                }
            }

            if (existing != null)
            {
                GameInvitations.Remove(existing);
            }

            if (!_accountAvailability.IsAccountDeleted(newInvitation.SenderUserId))
            {
                GameInvitations.Add(newInvitation);
            }
        }

        private FriendItemViewModel FindFriendById(int friendUserId)
        {
            FriendItemViewModel found = null;

            foreach (FriendItemViewModel item in _allFriends)
            {
                if (item.UserId == friendUserId)
                {
                    found = item;
                }
            }

            return found;
        }

        private bool CanUseSocialFeatures()
        {
            return PlayerProfiles.CanUseSocialFeatures;
        }

        private async Task ExecuteOpenManageFriendRequestsAsync()
        {
            if (CanUseSocialFeatures())
            {
                await OpenFriendRequestsAndRefreshAsync();
            }
        }

        private async Task OpenFriendRequestsAndRefreshAsync()
        {
            try
            {
                _navigationService.ShowDialog(ViewId.ManageFriendRequestDialog);
                await LoadFriendsListAsync();
            }
            catch (InvalidOperationException ex)
            {
                _logger.Error(ex, LogOpenFriendRequestsDialogError);
                _dialogService?.ShowError(MessageCode.UnexpectedError);
            }
        }

        private void ExecuteAddFriend()
        {
            if (CanUseSocialFeatures())
            {
                _navigationService.NavigateTo(ViewId.SendFriendRequest);
            }
        }

        private async Task ExecuteDeleteFriendAsync(object parameter)
        {
            FriendItemViewModel targetFriend = parameter as FriendItemViewModel;
            int currentUserId = _userSession.GetAuthenticatedUserId();

            if (targetFriend != null && IsValidUserId(currentUserId) &&
                (_dialogService == null || _dialogService.IsConfirmationAccepted(MessageCode.FriendConfirmDelete)))
            {
                FriendshipOperationResult result = await _friendshipSession.Client.RemoveFriendAsync(currentUserId,
                    targetFriend.UserId);

                if (result == null)
                {
                    _logger.Error(LogDeleteFriendUnavailable, targetFriend.UserId);
                    _dialogService?.ShowError(MessageCode.ConnectionFailed);
                }
                else if (result.IsSuccess)
                {
                    _allFriends.Remove(targetFriend);
                    Friends.Remove(targetFriend);
                }
                else
                {
                    _logger.Warning(LogDeleteFriendRejected, targetFriend.UserId, result.FailureReason);
                    int messageCode = FriendshipFailureMessageMapper.ResolveSocialFailureCode(result.FailureReason);
                    _dialogService?.ShowWarning(messageCode);
                }
            }
        }

        private async Task ExecuteInviteFriendAsync(object parameter)
        {
            FriendItemViewModel targetFriend = parameter as FriendItemViewModel;
            int currentUserId = _userSession.GetAuthenticatedUserId();
            Model.GameServices.Lobby activeLobby = _lobbySession.CurrentLobby;
            bool canSendInvitation = targetFriend != null && IsValidUserId(currentUserId)
                && _lobbySession.HasActiveLobby && activeLobby != null;

            if (canSendInvitation)
            {
                bool isAuthorized = await IsReentryAuthorizedAsync(activeLobby, currentUserId, targetFriend.UserId);
                if (isAuthorized)
                {
                    await DispatchGameInvitationAsync(activeLobby, currentUserId, targetFriend.UserId);
                }
            }
        }

        private async Task<bool> IsReentryAuthorizedAsync(Model.GameServices.Lobby activeLobby, int inviterUserId,
            int targetUserId)
        {
            bool isAuthorized = false;
            Model.GameServices.LobbyResult reentryAuthorization =
                await _lobbySession.Client.AuthorizeKickedPlayerReentryAsync(
                    activeLobby.LobbyCode, inviterUserId, targetUserId);

            if (reentryAuthorization == null)
            {
                _logger.Error(LogAuthorizeReentryUnavailable, activeLobby.LobbyCode, targetUserId);
                _dialogService?.ShowError(MessageCode.ConnectionFailed);
            }
            else if (!reentryAuthorization.IsSuccess)
            {
                _logger.Warning(LogAuthorizeReentryRejected, activeLobby.LobbyCode, targetUserId,
                    reentryAuthorization.FailureReason);
                int messageCode = LobbyFailureMessageMapper.ResolveEntryRejectionCode(
                    reentryAuthorization.FailureReason);
                _dialogService?.ShowWarning(messageCode);
            }
            else
            {
                isAuthorized = true;
            }

            return isAuthorized;
        }

        private async Task DispatchGameInvitationAsync(Model.GameServices.Lobby activeLobby, int senderUserId,
            int receiverUserId)
        {
            int currentPlayerCount = activeLobby.Players != null
                ? activeLobby.Players.Length
                : 1;
            string senderUsername = _userSession.CurrentUser != null
                ? _userSession.CurrentUser.Username
                : string.Empty;

            GameInvitation invitation = new GameInvitation
            {
                SenderUserId = senderUserId,
                SenderUsername = senderUsername,
                ReceiverUserId = receiverUserId,
                LobbyCode = activeLobby.LobbyCode,
                TargetMissionCount = activeLobby.TargetMissionCount,
                CurrentPlayerCount = currentPlayerCount,
                PlayerLimit = activeLobby.PlayerLimit
            };

            bool isInvitationSent = await _friendshipSession.Client.IsGameInvitationSentAsync(invitation);
            if (isInvitationSent)
            {
                _dialogService?.ShowInformation(MessageCode.FriendInvitationSent);
            }
            else
            {
                _dialogService?.ShowError(MessageCode.ConnectionFailed);
            }
        }

        private async Task ExecuteAcceptGameInvitationAsync(object parameter)
        {
            GameInvitationItemViewModel invitationItem = parameter as GameInvitationItemViewModel;
            int currentUserId = _userSession.EnsureActiveUserId();

            if (invitationItem != null && !string.IsNullOrWhiteSpace(invitationItem.LobbyCode))
            {
                _lobbySession.ClearLobby();
                Model.GameServices.LobbyResult result = await _lobbySession.Client.JoinLobbyByCodeAsync(
                    invitationItem.LobbyCode.Trim().ToUpperInvariant(), currentUserId);

                if (result == null)
                {
                    _logger.Error(LogJoinInvitedLobbyUnavailable, invitationItem.LobbyCode);
                    _dialogService?.ShowError(MessageCode.ConnectionFailed);
                }
                else if (!result.IsSuccess || result.Lobby == null)
                {
                    _logger.Warning(LogJoinInvitedLobbyRejected, invitationItem.LobbyCode, result.FailureReason);
                    int messageCode = LobbyFailureMessageMapper.ResolveEntryRejectionCode(result.FailureReason);
                    _dialogService?.ShowWarning(messageCode);
                    GameInvitations.Remove(invitationItem);
                }
                else
                {
                    _lobbySession.SetLobby(result.Lobby);
                    GameInvitations.Remove(invitationItem);
                    _navigationService.NavigateTo(ViewId.Lobby);
                }
            }
        }

        private void ExecuteRejectGameInvitation(object parameter)
        {
            if (parameter is GameInvitationItemViewModel invitationItem)
            {
                GameInvitations.Remove(invitationItem);
            }
        }

        private async Task ExecuteFilterFriendsAsync()
        {
            _isFilteringOnlineOnly = !_isFilteringOnlineOnly;
            await LoadFriendsListAsync();
        }

        public void Dispose()
        {
            _accountAvailability.Dispose();
            IFriendshipClient client = _socialClient;
            _socialClient = client;
            client.FriendStatusChanged -= OnServerFriendStatusChanged;
            client.FriendRemoved -= OnServerFriendRemoved;
            client.GameInvitationReceived -= OnServerGameInvitationReceived;
            _friendshipSession.FriendsListChanged -= OnSessionFriendsListChanged;
        }

        private bool IsValidUserId(int userId)
        {
            return userId > 0;
        }
    }
}
