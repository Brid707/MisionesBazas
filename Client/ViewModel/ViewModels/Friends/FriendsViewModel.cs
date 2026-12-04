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
        private const int ServerErrorCodeLobbyFull = 104;
        private const string LogLoadFriendsUnavailable =
            "Could not load friends list for UserId={UserId}: server returned null.";
        private const string LogOpenFriendRequestsDialogError = "Error opening friend requests dialog.";
        private const string LogDeleteFriendUnavailable =
            "Could not remove FriendUserId={FriendUserId}: service unavailable.";
        private const string LogDeleteFriendRejected =
            "Removing FriendUserId={FriendUserId} failed with ErrorCode={ErrorCode}.";
        private const string LogJoinInvitedLobbyUnavailable =
            "Could not join LobbyCode={LobbyCode}: service unavailable.";
        private const string LogJoinInvitedLobbyRejected =
            "Joining LobbyCode={LobbyCode} failed with ErrorCode={ErrorCode}.";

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
        public FriendsViewModel(ViewModelUiServices uiServices, IFriendshipSession friendshipSession,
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
            _accountAvailability = new AccountAvailabilitySubscription(friendshipSession, RemoveDeletedAccount,
                InitializeSocialStateAsync);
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

        /// <summary>Gets the shared profile-opening actions for this screen.</summary>
        public PlayerProfileCommands PlayerProfiles { get; }

        /// <summary>
        /// Gets the observable collection of friends currently displayed in the sidebar.
        /// </summary>
        public ObservableCollection<FriendItemViewModel> Friends { get; }

        /// <summary>
        /// Gets the observable collection of incoming match invitations displayed in the sidebar.
        /// </summary>
        public ObservableCollection<GameInvitationItemViewModel> GameInvitations { get; }

        /// <summary>
        /// Gets or sets a value indicating whether the friends bar is hosted inside an active match lobby.
        /// </summary>
        public bool IsInLobby
        {
            get => _isInLobby;
            set => SetProperty(ref _isInLobby, value);
        }

        /// <summary>
        /// Gets the command that displays the pending and incoming friend requests dialog.
        /// </summary>
        public ICommand OpenManageFriendRequestsCommand { get; }

        /// <summary>
        /// Gets the command that navigates to the page for dispatching new friend requests.
        /// </summary>
        public ICommand AddFriendCommand { get; }

        /// <summary>
        /// Gets the command that navigates to a selected user profile.
        /// </summary>
        public ICommand ViewProfileCommand => PlayerProfiles.OpenByUserIdCommand;

        /// <summary>
        /// Gets the command that removes a friendship connection.
        /// </summary>
        public ICommand DeleteFriendCommand { get; }

        /// <summary>
        /// Gets the command that invites a friend to join the current lobby match.
        /// </summary>
        public ICommand InviteFriendCommand { get; }

        /// <summary>
        /// Gets the command that accepts an incoming match invitation and joins the lobby.
        /// </summary>
        public ICommand AcceptGameInvitationCommand { get; }

        /// <summary>
        /// Gets the command that dismisses an incoming match invitation.
        /// </summary>
        public ICommand RejectGameInvitationCommand { get; }

        /// <summary>
        /// Gets the command that filters or refreshes the friends list.
        /// </summary>
        public ICommand FilterFriendsCommand { get; }

        private async Task InitializeSocialStateAsync()
        {
            int currentUserId = GetAuthenticatedUserId();

            if (IsValidUserId(currentUserId))
            {
                await _friendshipSession.Client.SubscribeSocialEventsAsync(currentUserId);
                await LoadFriendsListAsync();
            }
        }

        private async Task LoadFriendsListAsync()
        {
            int currentUserId = GetAuthenticatedUserId();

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
                        FriendItemViewModel item = new FriendItemViewModel(
                            friend.UserId,
                            friend.Username,
                            friend.IsOnline);
                        _allFriends.Add(item);
                    }
                }
            }
            else
            {
                _logger.Warning(LogLoadFriendsUnavailable, currentUserId);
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
                GameInvitationItemViewModel invitationItem = new GameInvitationItemViewModel(new GameInvitationDetails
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
            int currentUserId = GetAuthenticatedUserId();

            if (targetFriend != null && IsValidUserId(currentUserId))
            {
                OperationResult result = await _friendshipSession.Client.RemoveFriendAsync(currentUserId,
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
                    _logger.Warning(LogDeleteFriendRejected, targetFriend.UserId, result.ErrorCode);
                    _dialogService?.ShowWarning(MessageCode.UnexpectedError);
                }
            }
        }

        private async Task ExecuteInviteFriendAsync(object parameter)
        {
            FriendItemViewModel targetFriend = parameter as FriendItemViewModel;
            int currentUserId = GetAuthenticatedUserId();
            Model.GameServices.Lobby activeLobby = _lobbySession.CurrentLobby;
            bool canSendInvitation = targetFriend != null && IsValidUserId(currentUserId)
                && _lobbySession.HasActiveLobby && activeLobby != null;

            if (canSendInvitation)
            {
                string senderUsername;
                int currentPlayerCount = activeLobby.Players != null
                    ? activeLobby.Players.Length
                    : 1;

                if (_userSession.CurrentUser != null)
                {
                    senderUsername = _userSession.CurrentUser.Username;
                }
                else
                {
                    senderUsername = string.Empty;
                }

                GameInvitation invitation = new GameInvitation
                {
                    SenderUserId = currentUserId,
                    SenderUsername = senderUsername,
                    ReceiverUserId = targetFriend.UserId,
                    LobbyCode = activeLobby.LobbyCode,
                    TargetMissionCount = activeLobby.TargetMissionCount,
                    CurrentPlayerCount = currentPlayerCount,
                    PlayerLimit = activeLobby.PlayerLimit
                };

                await _friendshipSession.Client.SendGameInvitationAsync(invitation);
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
                    _logger.Warning(LogJoinInvitedLobbyRejected, invitationItem.LobbyCode, result.ErrorCode);
                    int messageCode = result.ErrorCode == ServerErrorCodeLobbyFull
                        ? MessageCode.EnterGameCodeLobbyAlreadyFull
                        : MessageCode.EnterGameCodeInvalidCode;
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

        private int GetAuthenticatedUserId()
        {
            int userId = 0;

            if (_userSession.IsAuthenticated && _userSession.CurrentUser != null)
            {
                userId = _userSession.CurrentUser.IdUser;
            }

            return userId;
        }

        private bool IsValidUserId(int userId)
        {
            return userId > 0;
        }
    }
}
