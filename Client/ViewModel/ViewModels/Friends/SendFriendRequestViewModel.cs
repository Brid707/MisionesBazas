using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows.Input;
using Model.IFriendsRequestService;
using Model.Session;
using TrickTakingMissions.Logging.Abstractions.Ports;
using ViewModel.Base;
using ViewModel.Constants;
using ViewModel.Models;
using ViewModel.Services;

namespace ViewModel.ViewModels
{
    /// <summary>
    /// ViewModel for searching players, dispatching friend invitations, and cancelling sent requests.
    /// </summary>
    public sealed class SendFriendRequestViewModel : ViewModelBase
    {
        private const string LogLoadSentRequestsUnavailable =
            "Could not load sent friend requests for UserId={UserId}: server returned null.";
        private const string LogSendFriendRequestUnavailable =
            "Could not send friend request for UserId={UserId}: service unavailable.";
        private const string LogSendFriendRequestRejected =
            "Send friend request failed for UserId={UserId} with ErrorCode={ErrorCode}.";
        private const string LogCancelFriendRequestUnavailable =
            "Could not cancel friend request to ReceiverUserId={ReceiverUserId}: service unavailable.";
        private const string LogCancelFriendRequestRejected =
            "Cancel friend request to ReceiverUserId={ReceiverUserId} failed with ErrorCode={ErrorCode}.";

        private readonly INavigationService _navigationService;
        private readonly IDialogService _dialogService;
        private readonly ILoggerService _logger;
        private readonly IFriendshipSession _friendshipSession;
        private string _username;

        /// <summary>
        /// Initializes a new instance of <see cref="SendFriendRequestViewModel"/> using default session state.
        /// </summary>
        /// <param name="uiServices">Grouped navigation, dialog and logging services.</param>
        public SendFriendRequestViewModel(ViewModelUiServices uiServices)
            : this(uiServices, FriendshipSession.Current)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="SendFriendRequestViewModel"/> class with explicit dependencies.
        /// </summary>
        /// <param name="uiServices">Grouped navigation, dialog and logging services.</param>
        /// <param name="friendshipSession">Active social session providing friend request services.</param>
        public SendFriendRequestViewModel(
            ViewModelUiServices uiServices,
            IFriendshipSession friendshipSession)
        {
            if (uiServices == null)
            {
                throw new ArgumentNullException(nameof(uiServices));
            }

            _navigationService = uiServices.NavigationService;
            PlayerProfiles = uiServices.PlayerProfiles;
            _dialogService = uiServices.DialogService;
            _logger = uiServices.Logger;
            _friendshipSession = friendshipSession ?? throw new ArgumentNullException(nameof(friendshipSession));
            _username = string.Empty;

            SentRequests = new ObservableCollection<FriendRequestItemViewModel>();

            BackCommand = new RelayCommand(ExecuteBack);
            SendCommand = new AsyncRelayCommand(ExecuteSendAsync);
            CancelSentRequestCommand = new AsyncRelayCommand(ExecuteCancelSentRequestAsync);

            _ = LoadSentRequestsAsync();
        }

        /// <summary>Gets the shared profile-opening actions for this screen.</summary>
        public PlayerProfileCommands PlayerProfiles { get; }

        /// <summary>
        /// Gets the observable collection of pending outgoing friend requests sent by the current player.
        /// </summary>
        public ObservableCollection<FriendRequestItemViewModel> SentRequests { get; }

        /// <summary>
        /// Gets or sets the target player's username to which the friend request will be sent.
        /// </summary>
        public string Username
        {
            get => _username;
            set => SetProperty(ref _username, value);
        }

        /// <summary>
        /// Gets the command that navigates back to the preceding view.
        /// </summary>
        public ICommand BackCommand { get; }

        /// <summary>
        /// Gets the command that validates input and dispatches a friend request to the target player.
        /// </summary>
        public ICommand SendCommand { get; }

        /// <summary>
        /// Gets the command that cancels an existing pending outgoing request.
        /// </summary>
        public ICommand CancelSentRequestCommand { get; }

        private async Task LoadSentRequestsAsync()
        {
            int currentUserId = GetAuthenticatedUserId();

            if (currentUserId > 0)
            {
                IList<FriendRequest> requestsFromServer =
                    await _friendshipSession.RequestClient.GetSentFriendRequestByUserIdAsync(currentUserId);
                PopulateSentRequests(requestsFromServer, currentUserId);
            }
        }

        private void PopulateSentRequests(IList<FriendRequest> requestsFromServer, int currentUserId)
        {
            SentRequests.Clear();

            if (requestsFromServer != null)
            {
                foreach (FriendRequest request in requestsFromServer)
                {
                    if (request != null)
                    {
                        FriendRequestItemViewModel item = new FriendRequestItemViewModel(new FriendRequestDetails
                        {
                            SenderUserId = request.SenderUserId,
                            SenderUsername = request.SenderUsername,
                            ReceiverUserId = request.ReceiverUserId,
                            ReceiverUsername = request.ReceiverUsername,
                            RequestedAt = request.RequestedAt
                        });
                        SentRequests.Add(item);
                    }
                }
            }
            else
            {
                _logger.Warning(LogLoadSentRequestsUnavailable, currentUserId);
            }
        }

        private void ExecuteBack()
        {
            _navigationService.GoBack();
        }

        private async Task ExecuteSendAsync()
        {
            string trimmedUsername = _username?.Trim();

            if (string.IsNullOrWhiteSpace(trimmedUsername))
            {
                _dialogService.ShowWarning(MessageCode.EmptyFriendUsername);
            }
            else
            {
                int currentUserId = GetAuthenticatedUserId();

                if (currentUserId > 0)
                {
                    OperationResult result = await _friendshipSession.RequestClient.SendFriendRequestAsync(
                        currentUserId,
                        trimmedUsername);

                    if (result == null)
                    {
                        _logger.Error(LogSendFriendRequestUnavailable, currentUserId);
                        _dialogService.ShowError(MessageCode.ConnectionFailed);
                    }
                    else if (!result.IsSuccess)
                    {
                        _logger.Warning(LogSendFriendRequestRejected, currentUserId, result.ErrorCode);
                        _dialogService.ShowWarning(MessageCode.UnexpectedError);
                    }
                    else
                    {
                        Username = string.Empty;
                        await LoadSentRequestsAsync();
                    }
                }
                else
                {
                    _dialogService.ShowWarning(MessageCode.UnexpectedError);
                }
            }
        }

        private async Task ExecuteCancelSentRequestAsync(object parameter)
        {
            FriendRequestItemViewModel requestItem = parameter as FriendRequestItemViewModel;
            int currentUserId = GetAuthenticatedUserId();

            if (requestItem != null && currentUserId > 0)
            {
                OperationResult result = await _friendshipSession.RequestClient.CancelFriendRequestAsync(
                    currentUserId,
                    requestItem.ReceiverUserId);

                if (result == null)
                {
                    _logger.Error(LogCancelFriendRequestUnavailable, requestItem.ReceiverUserId);
                    _dialogService.ShowError(MessageCode.ConnectionFailed);
                }
                else if (result.IsSuccess)
                {
                    SentRequests.Remove(requestItem);
                }
                else
                {
                    _logger.Warning(LogCancelFriendRequestRejected, requestItem.ReceiverUserId, result.ErrorCode);
                    _dialogService.ShowWarning(MessageCode.UnexpectedError);
                }
            }
        }

        private static int GetAuthenticatedUserId()
        {
            int userId = 0;

            if (UserSession.Current.IsAuthenticated && UserSession.Current.CurrentUser != null)
            {
                userId = UserSession.Current.CurrentUser.IdUser;
            }

            return userId;
        }
    }
}
