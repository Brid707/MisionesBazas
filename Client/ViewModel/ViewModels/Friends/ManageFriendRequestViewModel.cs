using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;

using Model.IFriendsRequestService;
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
            "Friend request operation {Operation} for SenderUserId={SenderUserId} rejected with ErrorCode={ErrorCode}.";

        private readonly AccountAvailabilitySubscription _accountAvailability;
        private IFriendshipClient _socialClient;
        private readonly IFriendshipSession _friendshipSession;
        private readonly IUserSession _userSession;
        private readonly IDialogService _dialogService;
        private readonly ILoggerService _logger;
        private readonly SynchronizationContext _uiSyncContext;
        private bool _hasPendingRequests;

        /// <summary>Initializes social actions and profile navigation from the shared UI dependencies.</summary>
        public ManageFriendRequestViewModel(IFriendshipSession friendshipSession, ViewModelUiServices uiServices)
            : this(friendshipSession, uiServices.DialogService, uiServices.Logger)
        {
            _userSession = uiServices.UserSession;
            PlayerProfiles = uiServices.PlayerProfiles;
        }

        /// <summary>
        /// Initializes a new instance without an optional dialog service.
        /// </summary>
        /// <param name="friendshipSession">Active social session providing friend request services.</param>
        /// <param name="logger">Structured logger for recording social operation failures.</param>
        public ManageFriendRequestViewModel(IFriendshipSession friendshipSession, ILoggerService logger)
            : this(friendshipSession, null, logger)
        {
        }

        /// <summary>
        /// Initializes a new instance of <see cref="ManageFriendRequestViewModel"/> with explicit dependencies.
        /// </summary>
        /// <param name="friendshipSession">Active social session providing friend request services.</param>
        /// <param name="dialogService">Optional dialog service for displaying error alerts.</param>
        /// <param name="logger">Structured logger for recording social operation failures.</param>
        public ManageFriendRequestViewModel(
            IFriendshipSession friendshipSession,
            IDialogService dialogService,
            ILoggerService logger)
        {
            _friendshipSession = friendshipSession;
            _dialogService = dialogService;
            _logger = logger;
            _uiSyncContext = SynchronizationContext.Current;

            PendingRequests = new ObservableCollection<FriendRequestItemViewModel>();
            _accountAvailability = new AccountAvailabilitySubscription(friendshipSession, RemoveDeletedAccount,
                LoadPendingRequestsAsync);
            _hasPendingRequests = false;

            CloseCommand = new RelayCommand(ExecuteClose);
            AcceptRequestCommand = new AsyncRelayCommand(ExecuteAcceptRequestAsync);
            RejectRequestCommand = new AsyncRelayCommand(ExecuteRejectRequestAsync);
            LoadRequestsCommand = new AsyncRelayCommand(LoadPendingRequestsAsync);

            _socialClient = _friendshipSession.Client;
            _socialClient.FriendRequestReceived += OnServerFriendRequestReceived;
            _ = LoadPendingRequestsAsync();
        }

        /// <summary>Gets the shared profile-opening actions for this screen.</summary>
        public PlayerProfileCommands PlayerProfiles { get; } =
            new PlayerProfileCommands(new ViewModel.Models.PlayerProfileCommandDependencies());

        /// <summary>
        /// Occurs when the dialog window requests to close.
        /// </summary>
        public event EventHandler RequestClose;

        /// <summary>
        /// Gets the observable collection of pending incoming friend requests.
        /// </summary>
        public ObservableCollection<FriendRequestItemViewModel> PendingRequests { get; }

        /// <summary>
        /// Gets or sets a value indicating whether there are pending friend requests to display.
        /// </summary>
        public bool HasPendingRequests
        {
            get => _hasPendingRequests;
            set
            {
                if (SetProperty(ref _hasPendingRequests, value))
                {
                    OnPropertyChanged(nameof(HasNoPendingRequests));
                }
            }
        }

        /// <summary>
        /// Gets a value indicating whether the pending requests collection is empty.
        /// </summary>
        public bool HasNoPendingRequests => !_hasPendingRequests;

        /// <summary>
        /// Gets the command that dismisses the friend request management dialog.
        /// </summary>
        public ICommand CloseCommand { get; }

        /// <summary>
        /// Gets the command that accepts an incoming friend request.
        /// </summary>
        public ICommand AcceptRequestCommand { get; }

        /// <summary>
        /// Gets the command that rejects an incoming friend request.
        /// </summary>
        public ICommand RejectRequestCommand { get; }

        /// <summary>
        /// Gets the command that reloads pending friend requests from the backend.
        /// </summary>
        public ICommand LoadRequestsCommand { get; }

        private async Task LoadPendingRequestsAsync()
        {
            int currentUserId = GetAuthenticatedUserId();

            if (currentUserId > 0)
            {
                IList<FriendRequest> requestsFromServer =
                    await _friendshipSession.RequestClient.GetPendingFriendRequestByUserIdAsync(currentUserId);
                PopulatePendingRequests(requestsFromServer);
            }
            else
            {
                _logger.Warning(LogLoadPendingRequestsUnavailable, currentUserId);
                PendingRequests.Clear();
                HasPendingRequests = false;
            }
        }

        private void PopulatePendingRequests(IList<FriendRequest> requestsFromServer)
        {
            PendingRequests.Clear();

            if (requestsFromServer != null)
            {
                foreach (FriendRequest request in requestsFromServer)
                {
                    if (request != null && !_accountAvailability.IsAccountDeleted(request.SenderUserId) &&
                        !_accountAvailability.IsAccountDeleted(request.ReceiverUserId))
                    {
                        FriendRequestItemViewModel item = new FriendRequestItemViewModel(new FriendRequestDetails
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

            HasPendingRequests = PendingRequests.Count > 0;
        }

        private void OnServerFriendRequestReceived(object sender, FriendRequestReceivedEventArgs e)
        {
            Model.IFriendShipService.FriendRequest incomingRequest = e.FriendRequest;
            if (incomingRequest != null)
            {
                FriendRequestItemViewModel item = new FriendRequestItemViewModel(new FriendRequestDetails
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

            if (!hasExistingRequest && !_accountAvailability.IsAccountDeleted(item.SenderUserId))
            {
                PendingRequests.Add(item);
                HasPendingRequests = PendingRequests.Count > 0;
            }
        }

        private void ExecuteClose()
        {
            _socialClient.FriendRequestReceived -= OnServerFriendRequestReceived;
            RequestClose?.Invoke(this, EventArgs.Empty);
        }

        private async Task ExecuteAcceptRequestAsync(object parameter)
        {
            FriendRequestItemViewModel requestItem = parameter as FriendRequestItemViewModel;
            int currentUserId = GetAuthenticatedUserId();

            if (requestItem != null && currentUserId > 0)
            {
                OperationResult result = await _friendshipSession.RequestClient.AcceptFriendRequestAsync(
                    currentUserId,
                    requestItem.SenderUserId);

                if (TryApplyRequestDecisionResult(result, requestItem, OperationAcceptRequest))
                {
                    _friendshipSession.NotifyFriendsListChanged();
                }
            }
        }

        private async Task ExecuteRejectRequestAsync(object parameter)
        {
            FriendRequestItemViewModel requestItem = parameter as FriendRequestItemViewModel;
            int currentUserId = GetAuthenticatedUserId();

            if (requestItem != null && currentUserId > 0)
            {
                OperationResult result = await _friendshipSession.RequestClient.RejectFriendRequestAsync(currentUserId,
                    requestItem.SenderUserId);

                TryApplyRequestDecisionResult(result, requestItem, OperationRejectRequest);
            }
        }

        private bool TryApplyRequestDecisionResult(
            OperationResult result,
            FriendRequestItemViewModel requestItem,
            string operationName)
        {
            bool isDecisionApplied = false;

            if (result == null)
            {
                _logger.Error(LogFriendRequestDecisionUnavailable, operationName, requestItem.SenderUserId);
                _dialogService?.ShowError(MessageCode.ConnectionFailed);
            }
            else if (result.IsSuccess)
            {
                PendingRequests.Remove(requestItem);
                HasPendingRequests = PendingRequests.Count > 0;
                isDecisionApplied = true;
            }
            else
            {
                _logger.Warning(LogFriendRequestDecisionRejected, operationName,
                    requestItem.SenderUserId, result.ErrorCode);
                _dialogService?.ShowWarning(MessageCode.UnexpectedError);
            }

            return isDecisionApplied;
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

        public void Dispose()
        {
            _accountAvailability.Dispose();
            _socialClient.FriendRequestReceived -= OnServerFriendRequestReceived;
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
    }
}
