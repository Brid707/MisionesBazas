using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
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
    public sealed class SendFriendRequestViewModel : ViewModelBase, IDisposable
    {
        private const int TargetUserNotFoundErrorCode = 102;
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
        private AccountAvailabilitySubscription _accountAvailability;
        private readonly IFriendshipSession _friendshipSession;
        private readonly IUserSession _userSession;
        private string _username;

        /// <summary>
        /// Initializes a new instance of the <see cref="SendFriendRequestViewModel"/> class with explicit dependencies.
        /// </summary>
        /// <param name="uiServices">Grouped navigation, dialog and logging services.</param>
        /// <param name="friendshipSession">Active social session providing friend request services.</param>
        public SendFriendRequestViewModel(ViewModelUiServices uiServices, IFriendshipSession friendshipSession)
        {
            _navigationService = uiServices.NavigationService;
            PlayerProfiles = uiServices.PlayerProfiles;
            _dialogService = uiServices.DialogService;
            _logger = uiServices.Logger;
            _userSession = uiServices.UserSession;
            _friendshipSession = friendshipSession;
            _username = string.Empty;

            SentRequests = new ObservableCollection<FriendRequestItemViewModel>();
            _accountAvailability = new AccountAvailabilitySubscription(friendshipSession, RemoveDeletedAccount,
                LoadSentRequestsAsync);

            BackCommand = new RelayCommand(ExecuteBack);
            SendCommand = new AsyncRelayCommand(SendRequestAsync);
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
            set
            {
                if (SetProperty(ref _username, value))
                {
                    PlayerProfiles.NotifyUsernameChanged();
                }
            }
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

        public async Task SendRequestAsync()
        {
            string trimmedUsername = _username?.Trim();
            if (string.IsNullOrWhiteSpace(trimmedUsername))
            {
                _dialogService.ShowWarning(MessageCode.EmptyFriendUsername);
            }
            else
            {
                await SendToUsernameAsync(trimmedUsername);
            }
        }

        private async Task SendToUsernameAsync(string targetUsername)
        {
            int currentUserId = GetAuthenticatedUserId();
            if (currentUserId > 0)
            {
                OperationResult result = await _friendshipSession.RequestClient.SendFriendRequestAsync(
                    currentUserId, targetUsername);
                await ApplySendResultAsync(result, currentUserId, targetUsername);
            }
            else
            {
                _dialogService.ShowWarning(MessageCode.UnexpectedError);
            }
        }

        private async Task ApplySendResultAsync(OperationResult result, int currentUserId, string targetUsername)
        {
            if (result == null)
            {
                _logger.Error(LogSendFriendRequestUnavailable, currentUserId);
                _dialogService.ShowError(MessageCode.ConnectionFailed);
            }
            else if (!result.IsSuccess)
            {
                _logger.Warning(LogSendFriendRequestRejected, currentUserId, result.ErrorCode);
                ShowSendRejection(result.ErrorCode, targetUsername);
            }
            else
            {
                if (Username?.Trim() == targetUsername)
                {
                    Username = string.Empty;
                }
                await LoadSentRequestsAsync();
            }
        }

        private void ShowSendRejection(int errorCode, string targetUsername)
        {
            if (errorCode == TargetUserNotFoundErrorCode)
            {
                if (Username?.Trim() == targetUsername)
                {
                    PlayerProfiles.ShowUserNotFound();
                }
            }
            else
            {
                _dialogService.ShowWarning(MessageCode.UnexpectedError);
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

        private void RemoveDeletedAccount(int accountUserId)
        {
            foreach (FriendRequestItemViewModel request in SentRequests.Where(request =>
                request.SenderUserId == accountUserId || request.ReceiverUserId == accountUserId).ToArray())
            {
                SentRequests.Remove(request);
            }
        }

        public void Activate()
        {
            if (_accountAvailability.IsDisposed)
            {
                _accountAvailability = new AccountAvailabilitySubscription(_friendshipSession, RemoveDeletedAccount,
                    LoadSentRequestsAsync);
                _ = LoadSentRequestsAsync();
            }
        }

        public void Dispose()
        {
            _accountAvailability.Dispose();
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
