using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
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
    /// ViewModel for managing incoming friend requests, handling approvals and rejections.
    /// </summary>
    public sealed class ManageFriendRequestViewModel : ViewModelBase, IDisposable
    {
        private const string OperationAcceptRequest = "Accept";
        private const string OperationRejectRequest = "Reject";
        private const string LogLoadPendingRequestsUnavailable =
            "Could not load pending friend requests for UserId={UserId}: server returned null.";
        private const string LogFriendRequestDecisionUnavailable =
            "Friend request operation {Operation} for SenderUserId={SenderUserId} failed: service unavailable.";
        private const string LogFriendRequestDecisionRejected =
            "Friend request operation {Operation} for SenderUserId={SenderUserId} " +
            "rejected with FailureReason={FailureReason}.";

        private readonly AccountAvailabilitySubscription _accountAvailability;
        private IFriendshipClient _socialClient;
        private readonly IFriendshipSession _friendshipSession;
        private readonly IUserSession _userSession;
        private readonly IDialogService _dialogService;
        private readonly SocialQueryFeedback _queryFeedback;
        private readonly ILoggerService _logger;
        private readonly SynchronizationContext _uiSyncContext;
        private bool _hasPendingRequests;

        /// <summary>
        /// Initializes a new instance of the <see cref="ManageFriendRequestViewModel"/> class.
        /// </summary>
        /// <param name="friendshipSession">Active social session providing friend request services.</param>
        /// <param name="uiServices">Grouped dialog, session, profile and logging services.</param>
        public ManageFriendRequestViewModel(IFriendshipSession friendshipSession, ViewModelUiContext uiServices)
        {
            _friendshipSession = friendshipSession;
            _dialogService = uiServices.DialogService;
            _logger = uiServices.Logger;
            _userSession = uiServices.UserSession;
            PlayerProfiles = uiServices.PlayerProfiles;
            _uiSyncContext = SynchronizationContext.Current;

            PendingRequests = new ObservableCollection<FriendRequestItemViewModel>();
            _accountAvailability = new AccountAvailabilitySubscription(friendshipSession,
                new AccountAvailabilityHandlerContext
                {
                    UserSession = _userSession,
                    InvalidateSession = OnSessionInvalidated,
                    InvalidateAccount = RemoveDeletedAccount,
                    RefreshAsync = LoadPendingRequestsAsync
                }, _logger);
            _queryFeedback = new SocialQueryFeedback(_dialogService,
                () => _accountAvailability.CanUseSession, MessageCode.FriendRequestsStorageUnavailable);
            _hasPendingRequests = false;

            CloseCommand = new RelayCommand(ExecuteClose);
            AcceptRequestCommand = new AsyncRelayCommand(ExecuteAcceptRequestAsync);
            RejectRequestCommand = new AsyncRelayCommand(ExecuteRejectRequestAsync);
            LoadRequestsCommand = new AsyncRelayCommand(LoadPendingRequestsAsync);

            _socialClient = _friendshipSession.Client;
            _socialClient.FriendRequestReceived += OnServerFriendRequestReceived;
            _ = LoadPendingRequestsAsync();
        }

        public PlayerProfileCommandGroup PlayerProfiles { get; }

        /// <summary>
        /// Occurs when the dialog window requests to close.
        /// </summary>
        public event EventHandler CloseRequested;

        public ObservableCollection<FriendRequestItemViewModel> PendingRequests { get; }

        /// <summary>
        /// Gets a value indicating whether there are pending friend requests to display.
        /// </summary>
        public bool HasPendingRequests
        {
            get => _hasPendingRequests;
            private set
            {
                if (IsPropertyUpdated(ref _hasPendingRequests, value))
                {
                    OnPropertyChanged(nameof(HasNoPendingRequests));
                }
            }
        }

        /// <summary>
        /// Gets a value indicating whether the pending requests collection is empty.
        /// </summary>
        public bool HasNoPendingRequests => !_hasPendingRequests && !_queryFeedback.HasUnavailableStorage;

        public ICommand CloseCommand { get; }

        public ICommand AcceptRequestCommand { get; }

        public ICommand RejectRequestCommand { get; }

        public ICommand LoadRequestsCommand { get; }

        private async Task LoadPendingRequestsAsync()
        {
            int currentUserId = _userSession.GetAuthenticatedUserId();

            if (_accountAvailability.CanUseSession && currentUserId > 0)
            {
                await _queryFeedback.LoadAsync(
                    () => _friendshipSession.RequestClient.GetPendingFriendRequestByUserIdAsync(currentUserId),
                    items => PopulatePendingRequests(items, currentUserId));
                if (_accountAvailability.CanUseSession)
                {
                    OnPropertyChanged(nameof(HasNoPendingRequests));
                }
            }
            else
            {
                _logger.Warning(LogLoadPendingRequestsUnavailable, currentUserId);
                PendingRequests.Clear();
                HasPendingRequests = false;
            }
        }

        private void PopulatePendingRequests(IList<FriendRequest> requestsFromServer, int currentUserId)
        {
            PendingRequests.Clear();

            if (requestsFromServer != null)
            {
                foreach (FriendRequest request in requestsFromServer)
                {
                    if (request != null && !_accountAvailability.IsAccountDeleted(request.SenderUserId) &&
                        !_accountAvailability.IsAccountDeleted(request.ReceiverUserId))
                    {
                        FriendRequestItemViewModel item = new FriendRequestItemViewModel(new FriendRequestDetail
                        {
                            SenderUserId = request.SenderUserId,
                            SenderUsername = request.SenderUsername,
                            ReceiverUserId = request.ReceiverUserId,
                            ReceiverUsername = request.ReceiverUsername,
                            RequestedAt = request.RequestedAt
                        });
                        PendingRequests.Add(item);
                    }
                }
            }
            else
            {
                _logger.Warning(LogLoadPendingRequestsUnavailable, currentUserId);
                _dialogService?.ShowError(MessageCode.ConnectionFailed);
            }

            HasPendingRequests = PendingRequests.Count > 0;
        }

        private void OnServerFriendRequestReceived(object sender, FriendRequestReceivedEventArgs e)
        {
            FriendRequest incomingRequest = e.FriendRequest;
            if (incomingRequest != null)
            {
                FriendRequestItemViewModel item = new FriendRequestItemViewModel(new FriendRequestDetail
                {
                    SenderUserId = incomingRequest.SenderUserId,
                    SenderUsername = incomingRequest.SenderUsername,
                    ReceiverUserId = incomingRequest.ReceiverUserId,
                    ReceiverUsername = incomingRequest.ReceiverUsername,
                    RequestedAt = incomingRequest.RequestedAt
                });

                if (_uiSyncContext != null && SynchronizationContext.Current != _uiSyncContext)
                {
                    _uiSyncContext.Post(AddIncomingRequestOnUiThread, item);
                }
                else
                {
                    AddIncomingRequest(item);
                }
            }
        }

        private void AddIncomingRequestOnUiThread(object state)
        {
            if (state is FriendRequestItemViewModel item)
            {
                AddIncomingRequest(item);
            }
        }

        private void AddIncomingRequest(FriendRequestItemViewModel item)
        {
            bool hasExistingRequest = false;

            foreach (FriendRequestItemViewModel existing in PendingRequests)
            {
                if (existing.SenderUserId == item.SenderUserId)
                {
                    hasExistingRequest = true;
                }
            }

            if (_accountAvailability.CanUseSession && !hasExistingRequest &&
                !_accountAvailability.IsAccountDeleted(item.SenderUserId))
            {
                PendingRequests.Add(item);
                HasPendingRequests = PendingRequests.Count > 0;
            }
        }

        private void ExecuteClose()
        {
            _socialClient.FriendRequestReceived -= OnServerFriendRequestReceived;
            CloseRequested?.Invoke(this, EventArgs.Empty);
        }

        private async Task ExecuteAcceptRequestAsync(object parameter)
        {
            FriendRequestItemViewModel requestItem = parameter as FriendRequestItemViewModel;
            int currentUserId = _userSession.GetAuthenticatedUserId();

            if (_accountAvailability.CanUseSession && requestItem != null && currentUserId > 0)
            {
                FriendshipOperationResult result = await _friendshipSession.RequestClient.AcceptFriendRequestAsync(
                    currentUserId, requestItem.SenderUserId);
                if (!_accountAvailability.CanUseSession)
                {
                    return;
                }

                ApplyRequestDecision(result, requestItem, OperationAcceptRequest);
                if (result?.IsSuccess == true)
                {
                    _friendshipSession.NotifyFriendsListChanged();
                }
            }
        }

        private async Task ExecuteRejectRequestAsync(object parameter)
        {
            FriendRequestItemViewModel requestItem = parameter as FriendRequestItemViewModel;
            int currentUserId = _userSession.GetAuthenticatedUserId();

            if (_accountAvailability.CanUseSession && requestItem != null && currentUserId > 0)
            {
                FriendshipOperationResult result = await _friendshipSession.RequestClient.RejectFriendRequestAsync(
                    currentUserId, requestItem.SenderUserId);
                if (!_accountAvailability.CanUseSession)
                {
                    return;
                }

                ApplyRequestDecision(result, requestItem, OperationRejectRequest);
            }
        }

        private void ApplyRequestDecision(FriendshipOperationResult result, FriendRequestItemViewModel requestItem,
            string operationName)
        {
            if (result == null)
            {
                _logger.Error(LogFriendRequestDecisionUnavailable, operationName, requestItem.SenderUserId);
                _dialogService?.ShowError(MessageCode.ConnectionFailed);
            }
            else if (result.IsSuccess)
            {
                PendingRequests.Remove(requestItem);
                HasPendingRequests = PendingRequests.Count > 0;
            }
            else
            {
                _logger.Warning(LogFriendRequestDecisionRejected, operationName,
                    requestItem.SenderUserId, result.FailureReason);
                int messageCode = FriendshipFailureMessageMapper.ResolveFailureCode(result.FailureReason);
                _dialogService?.ShowWarning(messageCode);
            }
        }

        private void RemoveDeletedAccount(int accountUserId)
        {
            foreach (FriendRequestItemViewModel request in PendingRequests.Where(request =>
                request.SenderUserId == accountUserId || request.ReceiverUserId == accountUserId).ToArray())
            {
                PendingRequests.Remove(request);
            }
            HasPendingRequests = PendingRequests.Count > 0;
        }

        private void OnSessionInvalidated()
        {
            Dispose();
            CloseRequested?.Invoke(this, EventArgs.Empty);
        }

        public void Dispose()
        {
            _accountAvailability.Dispose();
            PendingRequests.Clear();
            HasPendingRequests = false;
            if (_socialClient != null)
            {
                _socialClient.FriendRequestReceived -= OnServerFriendRequestReceived;
            }
        }
    }
}
