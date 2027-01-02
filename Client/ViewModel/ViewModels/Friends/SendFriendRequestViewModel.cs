using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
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
    /// ViewModel for searching players, dispatching friend invitations, and cancelling sent requests.
    /// </summary>
    public sealed class SendFriendRequestViewModel : ViewModelBase, IDisposable
    {
        private const string LogLoadSentRequestsUnavailable =
            "Could not load sent friend requests for UserId={UserId}: server returned null.";
        private const string LogSendFriendRequestUnavailable =
            "Could not send friend request for UserId={UserId}: service unavailable.";
        private const string LogSendFriendRequestRejected =
            "Send friend request failed for UserId={UserId} with FailureReason={FailureReason}.";
        private const string LogCancelFriendRequestUnavailable =
            "Could not cancel friend request to ReceiverUserId={ReceiverUserId}: service unavailable.";
        private const string LogCancelFriendRequestRejected =
            "Cancel friend request to ReceiverUserId={ReceiverUserId} failed with FailureReason={FailureReason}.";

        private readonly INavigationService _navigationService;
        private readonly IDialogService _dialogService;
        private readonly SocialQueryFeedback _queryFeedback;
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
        public SendFriendRequestViewModel(ViewModelUiContext uiServices, IFriendshipSession friendshipSession)
        {
            _navigationService = uiServices.NavigationService;
            PlayerProfiles = uiServices.PlayerProfiles;
            _dialogService = uiServices.DialogService;
            _logger = uiServices.Logger;
            _userSession = uiServices.UserSession;
            _friendshipSession = friendshipSession;
            _username = string.Empty;

            SentRequests = new ObservableCollection<FriendRequestItemViewModel>();
            _accountAvailability = CreateAccountSubscription();

            _queryFeedback = new SocialQueryFeedback(_dialogService,
                () => _accountAvailability.CanUseSession, MessageCode.FriendRequestsStorageUnavailable);
            BackCommand = new RelayCommand(ExecuteBack);
            SendCommand = new AsyncRelayCommand(SendRequestAsync, () => _accountAvailability.CanUseSession);
            CancelSentRequestCommand = new AsyncRelayCommand(ExecuteCancelSentRequestAsync);

            _ = LoadSentRequestsAsync();
        }

        public PlayerProfileCommandGroup PlayerProfiles { get; }

        public ObservableCollection<FriendRequestItemViewModel> SentRequests { get; }

        /// <summary>
        /// Gets or sets the target player's username to which the friend request will be sent.
        /// </summary>
        public string Username
        {
            get => _username;
            set
            {
                if (IsPropertyUpdated(ref _username, value))
                {
                    PlayerProfiles.NotifyUsernameChanged();
                }
            }
        }

        public ICommand BackCommand { get; }

        public ICommand SendCommand { get; }

        public ICommand CancelSentRequestCommand { get; }

        private AccountAvailabilitySubscription CreateAccountSubscription()
        {
            return new AccountAvailabilitySubscription(_friendshipSession,
                new AccountAvailabilityHandlerContext
                {
                    UserSession = _userSession,
                    InvalidateSession = Dispose,
                    InvalidateAccount = RemoveDeletedAccount,
                    RefreshAsync = LoadSentRequestsAsync
                }, _logger);
        }

        private async Task LoadSentRequestsAsync()
        {
            int currentUserId = _userSession.GetAuthenticatedUserId();

            if (_accountAvailability.CanUseSession && currentUserId > 0)
            {
                await _queryFeedback.LoadAsync(
                    () => _friendshipSession.RequestClient.GetSentFriendRequestByUserIdAsync(currentUserId),
                    items => PopulateSentRequests(items, currentUserId));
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
                        FriendRequestItemViewModel item = new FriendRequestItemViewModel(new FriendRequestDetail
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
                _dialogService.ShowError(MessageCode.ConnectionFailed);
            }
        }

        private void ExecuteBack()
        {
            _navigationService.GoBack();
        }

        public async Task SendRequestAsync()
        {
            if (!_accountAvailability.CanUseSession)
            {
                return;
            }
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
            int currentUserId = _userSession.GetAuthenticatedUserId();
            if (_accountAvailability.CanUseSession && currentUserId > 0)
            {
                FriendshipOperationResult result = await _friendshipSession.RequestClient.SendFriendRequestAsync(
                    currentUserId, targetUsername);
                if (!_accountAvailability.CanUseSession)
                {
                    return;
                }
                await ApplySendResultAsync(result, currentUserId, targetUsername);
            }
            else
            {
                _dialogService.ShowWarning(MessageCode.UnexpectedError);
            }
        }

        private async Task ApplySendResultAsync(FriendshipOperationResult result, int currentUserId,
            string targetUsername)
        {
            if (result == null)
            {
                _logger.Error(LogSendFriendRequestUnavailable, currentUserId);
                _dialogService.ShowError(MessageCode.ConnectionFailed);
            }
            else if (!result.IsSuccess)
            {
                _logger.Warning(LogSendFriendRequestRejected, currentUserId, result.FailureReason);
                ShowSendRejection(result.FailureReason, targetUsername);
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

        private void ShowSendRejection(FriendshipFailureReason failureReason, string targetUsername)
        {
            if (failureReason == FriendshipFailureReason.UserNotFound)
            {
                if (Username?.Trim() == targetUsername)
                {
                    PlayerProfiles.ShowUserNotFound();
                }
            }
            else
            {
                int messageCode = FriendshipFailureMessageMapper.ResolveFailureCode(failureReason);
                _dialogService.ShowWarning(messageCode);
            }
        }

        private async Task ExecuteCancelSentRequestAsync(object parameter)
        {
            FriendRequestItemViewModel requestItem = parameter as FriendRequestItemViewModel;
            int currentUserId = _userSession.GetAuthenticatedUserId();

            if (_accountAvailability.CanUseSession && requestItem != null && currentUserId > 0)
            {
                FriendshipOperationResult result = await _friendshipSession.RequestClient.CancelFriendRequestAsync(
                    currentUserId, requestItem.ReceiverUserId);
                if (!_accountAvailability.CanUseSession)
                {
                    return;
                }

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
                    _logger.Warning(LogCancelFriendRequestRejected, requestItem.ReceiverUserId, result.FailureReason);
                    int messageCode = FriendshipFailureMessageMapper.ResolveFailureCode(result.FailureReason);
                    _dialogService.ShowWarning(messageCode);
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
                _accountAvailability = CreateAccountSubscription();
                _ = LoadSentRequestsAsync();
            }
        }

        public void Dispose()
        {
            _accountAvailability.Dispose();
            SentRequests.Clear();
        }
    }
}
