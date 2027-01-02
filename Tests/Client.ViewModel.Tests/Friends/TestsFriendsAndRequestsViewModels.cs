using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Model.Services;
using Model.Session;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions.Ports;
using ViewModel.Constants;
using ViewModel.Models;
using ViewModel.Services;
using ViewModel.ViewModels;

namespace Client.ViewModel.Tests.Friends
{
    [TestFixture]
    public sealed class TestsFriendsAndRequestsViewModels
    {
        private const string CurrentUsername = "pilot_host";
        private const string AccountSessionToken = "registered-token";
        private const string TargetUsername = "pilot_friend";
        private const string PaddedTargetUsername = "  pilot_friend  ";
        private const string SecondFriendUsername = "pilot_second";
        private const string LobbyCode = "FRD14";

        private const int CurrentUserId = 101;
        private const int TargetUserId = 102;
        private const int SecondFriendUserId = 103;
        private const int FourPlayerLimit = 4;
        private const int FiveMissions = 5;
        private const int ZeroCount = 0;
        private const int SingleItemCount = 1;
        private const int TwoItemsCount = 2;

        private INavigationService _navigationService;
        private IDialogService _dialogService;
        private ILoggerService _logger;
        private IUserSession _userSession;
        private IFriendshipSession _friendshipSession;
        private IFriendshipClient _friendshipClient;
        private IFriendsRequestClient _requestClient;
        private ILobbySession _lobbySession;
        private ILobbyClient _lobbyClient;

        [SetUp]
        public void SetUp()
        {
            _navigationService = Substitute.For<INavigationService>();
            _dialogService = Substitute.For<IDialogService>();
            _logger = Substitute.For<ILoggerService>();
            _userSession = Substitute.For<IUserSession>();
            _userSession.IsAuthenticated.Returns(true);
            _userSession.EnsureActiveUserId().Returns(CurrentUserId);
            _userSession.CurrentUser.Returns(new UserSessionData
            {
                IdUser = CurrentUserId,
                Username = CurrentUsername,
                AccountSessionToken = AccountSessionToken
            });
            _friendshipClient = Substitute.For<IFriendshipClient>();
            _friendshipClient.SubscribeSocialEventsAsync(CurrentUserId).Returns(Task.CompletedTask);
            _friendshipClient.GetFriendsListByUserIdAsync(CurrentUserId)
                .Returns(Task.FromResult<IList<Friend>>(new List<Friend>()));
            _requestClient = Substitute.For<IFriendsRequestClient>();
            _requestClient.GetSentFriendRequestByUserIdAsync(CurrentUserId)
                .Returns(Task.FromResult<IList<FriendRequest>>(new List<FriendRequest>()));
            _requestClient.GetPendingFriendRequestByUserIdAsync(CurrentUserId)
                .Returns(Task.FromResult<IList<FriendRequest>>(new List<FriendRequest>()));
            _friendshipSession = Substitute.For<IFriendshipSession>();
            _friendshipSession.Client.Returns(_friendshipClient);
            _friendshipSession.RequestClient.Returns(_requestClient);
            _lobbyClient = Substitute.For<ILobbyClient>();
            _lobbySession = Substitute.For<ILobbySession>();
            _lobbySession.Client.Returns(_lobbyClient);
        }

        [Test]
        public void Constructor_SendFriendRequestAuthenticatedUser_LoadsSentRequests()
        {
            _requestClient.GetSentFriendRequestByUserIdAsync(CurrentUserId).Returns(
                Task.FromResult<IList<FriendRequest>>(new List<FriendRequest>
                {
                    CreateFriendRequest(CurrentUserId, TargetUserId)
                }));

            SendFriendRequestViewModel viewModel = new SendFriendRequestViewModel(CreateUiServices(),
                _friendshipSession);

            Assert.That(viewModel.SentRequests.Count == SingleItemCount &&
                viewModel.SentRequests[ZeroCount].ReceiverUserId == TargetUserId, Is.True);
        }

        [Test]
        public void SendCommand_EmptyUsername_ShowsEmptyFriendUsernameWarning()
        {
            int shownWarningCode = ZeroCount;
            _dialogService.When(dialog => dialog.ShowWarning(Arg.Any<int>()))
                .Do(callInfo => shownWarningCode = callInfo.Arg<int>());
            SendFriendRequestViewModel viewModel = new SendFriendRequestViewModel(CreateUiServices(),
                _friendshipSession);

            viewModel.SendCommand.Execute(null);

            Assert.That(shownWarningCode, Is.EqualTo(MessageCode.EmptyFriendUsername));
        }

        [Test]
        public void SendCommand_ServerReturnsNull_ShowsConnectionFailedError()
        {
            _requestClient.SendFriendRequestAsync(CurrentUserId, TargetUsername)
                .Returns(Task.FromResult<FriendshipOperationResult>(null));
            int shownErrorCode = ZeroCount;
            _dialogService.When(dialog => dialog.ShowError(Arg.Any<int>()))
                .Do(callInfo => shownErrorCode = callInfo.Arg<int>());
            SendFriendRequestViewModel viewModel = new SendFriendRequestViewModel(CreateUiServices(),
                _friendshipSession);
            viewModel.Username = PaddedTargetUsername;

            viewModel.SendCommand.Execute(null);

            Assert.That(shownErrorCode, Is.EqualTo(MessageCode.ConnectionFailed));
        }

        [Test]
        public void SendCommand_SuccessfulSend_ClearsUsernameAndReloadsSentRequests()
        {
            _requestClient.SendFriendRequestAsync(CurrentUserId, TargetUsername).Returns(
                Task.FromResult(new FriendshipOperationResult { IsSuccess = true }));
            int loadCount = ZeroCount;
            _requestClient.GetSentFriendRequestByUserIdAsync(CurrentUserId).Returns(
                Task.FromResult<IList<FriendRequest>>(new List<FriendRequest>()));
            _requestClient.When(client => client.GetSentFriendRequestByUserIdAsync(CurrentUserId))
                .Do(_ => loadCount++);
            SendFriendRequestViewModel viewModel = new SendFriendRequestViewModel(CreateUiServices(),
                _friendshipSession);
            viewModel.Username = PaddedTargetUsername;

            viewModel.SendCommand.Execute(null);

            Assert.That(viewModel.Username == string.Empty && loadCount == TwoItemsCount, Is.True);
        }

        [Test]
        public void CancelSentRequestCommand_SuccessfulCancel_RemovesRequestFromCollection()
        {
            _requestClient.GetSentFriendRequestByUserIdAsync(CurrentUserId).Returns(
                Task.FromResult<IList<FriendRequest>>(new List<FriendRequest>
                {
                    CreateFriendRequest(CurrentUserId, TargetUserId)
                }));
            _requestClient.CancelFriendRequestAsync(CurrentUserId, TargetUserId).Returns(
                Task.FromResult(new FriendshipOperationResult { IsSuccess = true }));
            SendFriendRequestViewModel viewModel = new SendFriendRequestViewModel(CreateUiServices(),
                _friendshipSession);
            FriendRequestItemViewModel item = viewModel.SentRequests[ZeroCount];

            viewModel.CancelSentRequestCommand.Execute(item);

            Assert.That(viewModel.SentRequests.Count, Is.EqualTo(ZeroCount));
        }

        [Test]
        public void BackCommand_SendFriendRequestViewModel_NavigatesBack()
        {
            bool hasNavigatedBack = false;
            _navigationService.When(nav => nav.GoBack()).Do(_ => hasNavigatedBack = true);
            SendFriendRequestViewModel viewModel = new SendFriendRequestViewModel(CreateUiServices(),
                _friendshipSession);

            viewModel.BackCommand.Execute(null);

            Assert.That(hasNavigatedBack, Is.True);
        }

        [Test]
        public void Constructor_ManageFriendRequestsAuthenticatedUser_LoadsPendingRequests()
        {
            _requestClient.GetPendingFriendRequestByUserIdAsync(CurrentUserId).Returns(
                Task.FromResult<IList<FriendRequest>>(new List<FriendRequest>
                {
                    CreateFriendRequest(TargetUserId, CurrentUserId)
                }));

            using ManageFriendRequestViewModel viewModel = new ManageFriendRequestViewModel(_friendshipSession,
                CreateUiServices());

            Assert.That(viewModel.PendingRequests.Count, Is.EqualTo(SingleItemCount));
        }

        [Test]
        public void Constructor_ManageFriendRequestsUnauthenticatedUser_DoesNotShowPendingRequests()
        {
            _userSession.IsAuthenticated.Returns(false);

            using ManageFriendRequestViewModel viewModel = new ManageFriendRequestViewModel(_friendshipSession,
                CreateUiServices());

            Assert.That(viewModel.HasNoPendingRequests, Is.True);
        }

        [Test]
        public void LoadRequestsCommand_AuthenticatedUser_PopulatesPendingRequests()
        {
            _requestClient.GetPendingFriendRequestByUserIdAsync(CurrentUserId).Returns(
                Task.FromResult<IList<FriendRequest>>(new List<FriendRequest>
                {
                    CreateFriendRequest(TargetUserId, CurrentUserId)
                }));
            ManageFriendRequestViewModel viewModel = new ManageFriendRequestViewModel(_friendshipSession,
                CreateUiServices());

            viewModel.LoadRequestsCommand.Execute(null);

            Assert.That(viewModel.PendingRequests.Count == SingleItemCount &&
                viewModel.HasPendingRequests && !viewModel.HasNoPendingRequests, Is.True);
        }

        [Test]
        public void FriendRequestReceived_DuplicateSenderEvents_DeduplicatesPendingRequests()
        {
            ManageFriendRequestViewModel viewModel = new ManageFriendRequestViewModel(_friendshipSession,
                CreateUiServices());
            FriendRequest incoming = new FriendRequest
            {
                SenderUserId = TargetUserId,
                SenderUsername = TargetUsername,
                ReceiverUserId = CurrentUserId,
                ReceiverUsername = CurrentUsername,
                RequestedAt = DateTime.UtcNow
            };

            _friendshipClient.FriendRequestReceived += Raise.EventWith(new FriendRequestReceivedEventArgs(incoming));
            _friendshipClient.FriendRequestReceived += Raise.EventWith(new FriendRequestReceivedEventArgs(incoming));

            Assert.That(viewModel.PendingRequests.Count == SingleItemCount && viewModel.HasPendingRequests, Is.True);
        }

        [Test]
        public void AcceptRequestCommand_SuccessfulAcceptance_RemovesRequestAndNotifiesFriendsListChanged()
        {
            _requestClient.GetPendingFriendRequestByUserIdAsync(CurrentUserId).Returns(
                Task.FromResult<IList<FriendRequest>>(new List<FriendRequest>
                {
                    CreateFriendRequest(TargetUserId, CurrentUserId)
                }));
            _requestClient.AcceptFriendRequestAsync(CurrentUserId, TargetUserId).Returns(
                Task.FromResult(new FriendshipOperationResult { IsSuccess = true }));
            bool hasNotifiedFriendsChanged = false;
            _friendshipSession.When(session => session.NotifyFriendsListChanged())
                .Do(_ => hasNotifiedFriendsChanged = true);
            ManageFriendRequestViewModel viewModel = new ManageFriendRequestViewModel(_friendshipSession,
                CreateUiServices());
            viewModel.LoadRequestsCommand.Execute(null);
            FriendRequestItemViewModel item = viewModel.PendingRequests[ZeroCount];

            viewModel.AcceptRequestCommand.Execute(item);

            Assert.That(viewModel.PendingRequests.Count == ZeroCount && !viewModel.HasPendingRequests &&
                hasNotifiedFriendsChanged, Is.True);
        }

        [Test]
        public void RejectRequestCommand_SuccessfulRejection_RemovesRequestWithoutNotifyingFriendsChanged()
        {
            _requestClient.GetPendingFriendRequestByUserIdAsync(CurrentUserId).Returns(
                Task.FromResult<IList<FriendRequest>>(new List<FriendRequest>
                {
                    CreateFriendRequest(TargetUserId, CurrentUserId)
                }));
            _requestClient.RejectFriendRequestAsync(CurrentUserId, TargetUserId).Returns(
                Task.FromResult(new FriendshipOperationResult { IsSuccess = true }));
            bool hasNotifiedFriendsChanged = false;
            _friendshipSession.When(session => session.NotifyFriendsListChanged())
                .Do(_ => hasNotifiedFriendsChanged = true);
            ManageFriendRequestViewModel viewModel = new ManageFriendRequestViewModel(_friendshipSession,
                CreateUiServices());
            viewModel.LoadRequestsCommand.Execute(null);
            FriendRequestItemViewModel item = viewModel.PendingRequests[ZeroCount];

            viewModel.RejectRequestCommand.Execute(item);

            Assert.That(viewModel.PendingRequests.Count == ZeroCount && !hasNotifiedFriendsChanged, Is.True);
        }

        [Test]
        public void AcceptRequestCommand_ServerReturnsNull_ShowsConnectionFailedError()
        {
            _requestClient.GetPendingFriendRequestByUserIdAsync(CurrentUserId).Returns(
                Task.FromResult<IList<FriendRequest>>(new List<FriendRequest>
                {
                    CreateFriendRequest(TargetUserId, CurrentUserId)
                }));
            _requestClient.AcceptFriendRequestAsync(CurrentUserId, TargetUserId)
                .Returns(Task.FromResult<FriendshipOperationResult>(null));
            int shownErrorCode = ZeroCount;
            _dialogService.When(dialog => dialog.ShowError(Arg.Any<int>()))
                .Do(callInfo => shownErrorCode = callInfo.Arg<int>());
            ManageFriendRequestViewModel viewModel = new ManageFriendRequestViewModel(_friendshipSession,
                CreateUiServices());
            viewModel.LoadRequestsCommand.Execute(null);
            FriendRequestItemViewModel item = viewModel.PendingRequests[ZeroCount];

            viewModel.AcceptRequestCommand.Execute(item);

            Assert.That(shownErrorCode, Is.EqualTo(MessageCode.ConnectionFailed));
        }

        [Test]
        public void CloseCommand_ManageFriendRequests_RaisesCloseRequested()
        {
            ManageFriendRequestViewModel viewModel = new ManageFriendRequestViewModel(_friendshipSession,
                CreateUiServices());
            bool hasClosed = false;
            viewModel.CloseRequested += (_, __) => hasClosed = true;

            viewModel.CloseCommand.Execute(null);

            Assert.That(hasClosed, Is.True);
        }

        [Test]
        public void Constructor_FriendsViewModelAuthenticated_SubscribesAndLoadsFriendsList()
        {
            ConfigureTwoFriendsList();

            FriendsViewModel viewModel = new FriendsViewModel(CreateUiServices(), _friendshipSession, _lobbySession);

            Assert.That(viewModel.Friends.Count, Is.EqualTo(TwoItemsCount));
        }

        [Test]
        public void AddFriendCommand_RegisteredAccount_NavigatesToSendFriendRequest()
        {
            int navigatedViewId = ZeroCount;
            _navigationService.When(nav => nav.NavigateTo(Arg.Any<int>()))
                .Do(callInfo => navigatedViewId = callInfo.Arg<int>());
            FriendsViewModel viewModel = new FriendsViewModel(CreateUiServices(), _friendshipSession, _lobbySession);

            viewModel.AddFriendCommand.Execute(null);

            Assert.That(navigatedViewId, Is.EqualTo(ViewId.SendFriendRequest));
        }

        [Test]
        public void FilterFriendsCommand_ToggledOn_ShowsOnlyOnlineFriends()
        {
            ConfigureTwoFriendsList();
            FriendsViewModel viewModel = new FriendsViewModel(CreateUiServices(), _friendshipSession, _lobbySession);

            viewModel.FilterFriendsCommand.Execute(null);

            Assert.That(viewModel.Friends.Count == SingleItemCount &&
                viewModel.Friends[ZeroCount].UserId == TargetUserId, Is.True);
        }

        [Test]
        public void FriendStatusChanged_ExistingFriendGoesOnline_UpdatesFriendItemStatus()
        {
            ConfigureTwoFriendsList();
            FriendsViewModel viewModel = new FriendsViewModel(CreateUiServices(), _friendshipSession, _lobbySession);

            _friendshipClient.FriendStatusChanged += Raise.EventWith(
                new FriendStatusChangedEventArgs(SecondFriendUserId, true));

            Assert.That(viewModel.Friends[SingleItemCount].IsOnline, Is.True);
        }

        [Test]
        public void FriendRemoved_ServerEventRaised_RemovesMatchingFriend()
        {
            ConfigureTwoFriendsList();
            FriendsViewModel viewModel = new FriendsViewModel(CreateUiServices(), _friendshipSession, _lobbySession);

            _friendshipClient.FriendRemoved += Raise.EventWith(new FriendRemovedEventArgs(TargetUserId));

            Assert.That(viewModel.Friends.Count == SingleItemCount &&
                viewModel.Friends[ZeroCount].UserId == SecondFriendUserId, Is.True);
        }

        [Test]
        public void DeleteFriendCommand_SuccessfulRemoval_RemovesFriendFromList()
        {
            ConfigureTwoFriendsList();
            _dialogService.IsConfirmationAccepted(MessageCode.FriendConfirmDelete).Returns(true);
            _friendshipClient.RemoveFriendAsync(CurrentUserId, TargetUserId).Returns(
                Task.FromResult(new FriendshipOperationResult { IsSuccess = true }));
            FriendsViewModel viewModel = new FriendsViewModel(CreateUiServices(), _friendshipSession, _lobbySession);
            FriendItemViewModel friendItem = viewModel.Friends[ZeroCount];

            viewModel.DeleteFriendCommand.Execute(friendItem);

            Assert.That(viewModel.Friends.Count, Is.EqualTo(SingleItemCount));
        }

        [Test]
        public void DeleteFriendCommand_ConfirmationRejected_KeepsFriendInList()
        {
            ConfigureTwoFriendsList();
            _dialogService.IsConfirmationAccepted(MessageCode.FriendConfirmDelete).Returns(false);
            FriendsViewModel viewModel = new FriendsViewModel(CreateUiServices(), _friendshipSession, _lobbySession);
            FriendItemViewModel friendItem = viewModel.Friends[ZeroCount];

            viewModel.DeleteFriendCommand.Execute(friendItem);

            Assert.That(viewModel.Friends.Count, Is.EqualTo(TwoItemsCount));
        }

        [Test]
        public void DeleteFriendCommand_ServerRejectsRemoval_ShowsUnexpectedErrorWarning()
        {
            ConfigureTwoFriendsList();
            _dialogService.IsConfirmationAccepted(MessageCode.FriendConfirmDelete).Returns(true);
            _friendshipClient.RemoveFriendAsync(CurrentUserId, TargetUserId).Returns(Task.FromResult(
                new FriendshipOperationResult
                {
                    IsSuccess = false,
                    FailureReason = FriendshipFailureReason.PersistenceFailure
                }));
            int shownWarningCode = ZeroCount;
            _dialogService.When(dialog => dialog.ShowWarning(Arg.Any<int>()))
                .Do(callInfo => shownWarningCode = callInfo.Arg<int>());
            FriendsViewModel viewModel = new FriendsViewModel(CreateUiServices(), _friendshipSession, _lobbySession);
            FriendItemViewModel friendItem = viewModel.Friends[ZeroCount];

            viewModel.DeleteFriendCommand.Execute(friendItem);

            Assert.That(shownWarningCode, Is.EqualTo(MessageCode.UnexpectedError));
        }

        [Test]
        public void SendCommand_DuplicateRejection_ShowsDuplicateRequestWarning()
        {
            _requestClient.SendFriendRequestAsync(CurrentUserId, TargetUsername).Returns(Task.FromResult(
                new FriendshipOperationResult
                {
                    IsSuccess = false,
                    FailureReason = FriendshipFailureReason.Duplicate
                }));
            int shownWarningCode = ZeroCount;
            _dialogService.When(dialog => dialog.ShowWarning(Arg.Any<int>()))
                .Do(callInfo => shownWarningCode = callInfo.Arg<int>());
            SendFriendRequestViewModel viewModel = new SendFriendRequestViewModel(CreateUiServices(),
                _friendshipSession);
            viewModel.Username = PaddedTargetUsername;

            viewModel.SendCommand.Execute(null);

            Assert.That(shownWarningCode, Is.EqualTo(MessageCode.FriendRequestDuplicate));
        }

        [Test]
        public void AcceptGameInvitationCommand_LobbyInProgressRejection_ShowsMatchInProgressWarning()
        {
            _lobbyClient.JoinLobbyByCodeAsync(LobbyCode, CurrentUserId).Returns(Task.FromResult(new LobbyResult
            {
                IsSuccess = false,
                FailureReason = LobbyFailureReason.LobbyInProgress
            }));
            int shownWarningCode = ZeroCount;
            _dialogService.When(dialog => dialog.ShowWarning(Arg.Any<int>()))
                .Do(callInfo => shownWarningCode = callInfo.Arg<int>());
            FriendsViewModel viewModel = new FriendsViewModel(CreateUiServices(), _friendshipSession, _lobbySession);
            _friendshipClient.GameInvitationReceived += Raise.EventWith(
                new GameInvitationReceivedEventArgs(CreateGameInvitation()));
            GameInvitationItemViewModel invitationItem = viewModel.GameInvitations[ZeroCount];

            viewModel.AcceptGameInvitationCommand.Execute(invitationItem);

            Assert.That(shownWarningCode, Is.EqualTo(MessageCode.LobbyMatchInProgress));
        }

        [Test]
        public void InviteFriendCommand_ActiveLobbyPresent_AuthorizesReentryAndDispatchesGameInvitation()
        {
            ConfigureTwoFriendsList();
            ConfigureActiveLobbySession();
            bool hasAuthorizedReentry = false;
            _lobbyClient.AuthorizeKickedPlayerReentryAsync(LobbyCode, CurrentUserId, TargetUserId)
                .Returns(Task.FromResult(new LobbyResult { IsSuccess = true }));
            _lobbyClient.When(client => client.AuthorizeKickedPlayerReentryAsync(LobbyCode, CurrentUserId,
                TargetUserId)).Do(_ => hasAuthorizedReentry = true);
            GameInvitation sentInvitation = null;
            _friendshipClient.IsGameInvitationSentAsync(Arg.Any<GameInvitation>())
                .Returns(Task.FromResult(true));
            _friendshipClient.When(client => client.IsGameInvitationSentAsync(Arg.Any<GameInvitation>()))
                .Do(callInfo => sentInvitation = callInfo.Arg<GameInvitation>());
            FriendsViewModel viewModel = new FriendsViewModel(CreateUiServices(), _friendshipSession, _lobbySession);
            FriendItemViewModel friendItem = viewModel.Friends[ZeroCount];

            viewModel.InviteFriendCommand.Execute(friendItem);

            Assert.That(hasAuthorizedReentry && sentInvitation != null &&
                sentInvitation.ReceiverUserId == TargetUserId && sentInvitation.LobbyCode == LobbyCode, Is.True);
        }

        [Test]
        public void InviteFriendCommand_ReentryAuthorizationUnavailable_ShowsConnectionFailedAndDoesNotSend()
        {
            ConfigureTwoFriendsList();
            ConfigureActiveLobbySession();
            _lobbyClient.AuthorizeKickedPlayerReentryAsync(LobbyCode, CurrentUserId, TargetUserId)
                .Returns(Task.FromResult<LobbyResult>(null));
            bool hasSentInvitation = false;
            _friendshipClient.When(client => client.IsGameInvitationSentAsync(Arg.Any<GameInvitation>()))
                .Do(_ => hasSentInvitation = true);
            int shownErrorCode = ZeroCount;
            _dialogService.When(dialog => dialog.ShowError(Arg.Any<int>()))
                .Do(callInfo => shownErrorCode = callInfo.Arg<int>());
            FriendsViewModel viewModel = new FriendsViewModel(CreateUiServices(), _friendshipSession, _lobbySession);
            FriendItemViewModel friendItem = viewModel.Friends[ZeroCount];

            viewModel.InviteFriendCommand.Execute(friendItem);

            Assert.That(!hasSentInvitation && shownErrorCode == MessageCode.ConnectionFailed, Is.True);
        }

        [Test]
        public void InviteFriendCommand_ReentryAuthorizationRejected_ShowsWarningAndDoesNotSend()
        {
            ConfigureTwoFriendsList();
            ConfigureActiveLobbySession();
            _lobbyClient.AuthorizeKickedPlayerReentryAsync(LobbyCode, CurrentUserId, TargetUserId)
                .Returns(Task.FromResult(new LobbyResult
                {
                    IsSuccess = false,
                    FailureReason = LobbyFailureReason.LobbyInProgress
                }));
            bool hasSentInvitation = false;
            _friendshipClient.When(client => client.IsGameInvitationSentAsync(Arg.Any<GameInvitation>()))
                .Do(_ => hasSentInvitation = true);
            int shownWarningCode = ZeroCount;
            _dialogService.When(dialog => dialog.ShowWarning(Arg.Any<int>()))
                .Do(callInfo => shownWarningCode = callInfo.Arg<int>());
            FriendsViewModel viewModel = new FriendsViewModel(CreateUiServices(), _friendshipSession, _lobbySession);
            FriendItemViewModel friendItem = viewModel.Friends[ZeroCount];

            viewModel.InviteFriendCommand.Execute(friendItem);

            Assert.That(!hasSentInvitation && shownWarningCode == MessageCode.LobbyMatchInProgress, Is.True);
        }

        [Test]
        public void GameInvitationReceived_DuplicateSenderAndLobby_ReplacesPreviousInvitation()
        {
            FriendsViewModel viewModel = new FriendsViewModel(CreateUiServices(), _friendshipSession, _lobbySession);
            GameInvitation invitation = CreateGameInvitation();

            _friendshipClient.GameInvitationReceived += Raise.EventWith(
                new GameInvitationReceivedEventArgs(invitation));
            _friendshipClient.GameInvitationReceived += Raise.EventWith(
                new GameInvitationReceivedEventArgs(invitation));

            Assert.That(viewModel.GameInvitations.Count, Is.EqualTo(SingleItemCount));
        }

        [Test]
        public void RejectGameInvitationCommand_ExistingInvitation_RemovesInvitation()
        {
            FriendsViewModel viewModel = new FriendsViewModel(CreateUiServices(), _friendshipSession, _lobbySession);
            _friendshipClient.GameInvitationReceived += Raise.EventWith(
                new GameInvitationReceivedEventArgs(CreateGameInvitation()));
            GameInvitationItemViewModel invitationItem = viewModel.GameInvitations[ZeroCount];

            viewModel.RejectGameInvitationCommand.Execute(invitationItem);

            Assert.That(viewModel.GameInvitations.Count, Is.EqualTo(ZeroCount));
        }

        [Test]
        public void AcceptGameInvitationCommand_SuccessfulJoin_StoresLobbyAndNavigatesToLobby()
        {
            Lobby joinedLobby = new Lobby { LobbyCode = LobbyCode };
            _lobbyClient.JoinLobbyByCodeAsync(LobbyCode, CurrentUserId).Returns(Task.FromResult(
                new LobbyResult { IsSuccess = true, Lobby = joinedLobby }));
            int navigatedViewId = ZeroCount;
            _navigationService.When(nav => nav.NavigateTo(Arg.Any<int>()))
                .Do(callInfo => navigatedViewId = callInfo.Arg<int>());
            FriendsViewModel viewModel = new FriendsViewModel(CreateUiServices(), _friendshipSession, _lobbySession);
            _friendshipClient.GameInvitationReceived += Raise.EventWith(
                new GameInvitationReceivedEventArgs(CreateGameInvitation()));
            GameInvitationItemViewModel invitationItem = viewModel.GameInvitations[ZeroCount];

            viewModel.AcceptGameInvitationCommand.Execute(invitationItem);

            Assert.That(navigatedViewId == ViewId.Lobby && viewModel.GameInvitations.Count == ZeroCount, Is.True);
        }

        [Test]
        public void AcceptGameInvitationCommand_LobbyFullRejection_ShowsLobbyFullWarningAndRemovesInvitation()
        {
            _lobbyClient.JoinLobbyByCodeAsync(LobbyCode, CurrentUserId).Returns(Task.FromResult(new LobbyResult
            {
                IsSuccess = false,
                FailureReason = LobbyFailureReason.LobbyFull
            }));
            int shownWarningCode = ZeroCount;
            _dialogService.When(dialog => dialog.ShowWarning(Arg.Any<int>()))
                .Do(callInfo => shownWarningCode = callInfo.Arg<int>());
            FriendsViewModel viewModel = new FriendsViewModel(CreateUiServices(), _friendshipSession, _lobbySession);
            _friendshipClient.GameInvitationReceived += Raise.EventWith(
                new GameInvitationReceivedEventArgs(CreateGameInvitation()));
            GameInvitationItemViewModel invitationItem = viewModel.GameInvitations[ZeroCount];

            viewModel.AcceptGameInvitationCommand.Execute(invitationItem);

            Assert.That(shownWarningCode == MessageCode.EnterGameCodeLobbyAlreadyFull &&
                viewModel.GameInvitations.Count == ZeroCount, Is.True);
        }

        private void ConfigureActiveLobbySession()
        {
            _lobbySession.HasActiveLobby.Returns(true);
            _lobbySession.CurrentLobby.Returns(new Lobby
            {
                LobbyCode = LobbyCode,
                TargetMissionCount = FiveMissions,
                PlayerLimit = FourPlayerLimit
            });
        }

        private void ConfigureTwoFriendsList()
        {
            _friendshipClient.GetFriendsListByUserIdAsync(CurrentUserId).Returns(
                Task.FromResult<IList<Friend>>(new List<Friend>
                {
                    new Friend { UserId = TargetUserId, Username = TargetUsername, IsOnline = true },
                    new Friend
                    {
                        UserId = SecondFriendUserId,
                        Username = SecondFriendUsername,
                        IsOnline = false
                    }
                }));
        }

        [Test]
        public void FriendsListChanged_StorageFailure_KeepsVisibleFriends()
        {
            _friendshipClient.GetFriendsListByUserIdAsync(CurrentUserId).Returns(new List<Friend>
            {
                new Friend
                {
                    UserId = TargetUserId,
                    Username = TargetUsername
                }
            });
            using (var viewModel = new FriendsViewModel(CreateUiServices(), _friendshipSession, _lobbySession))
            {
                _friendshipClient.GetFriendsListByUserIdAsync(CurrentUserId).Returns(
                    Task.FromException<IList<Friend>>(new SocialQueryUnavailableException()));

                _friendshipSession.FriendsListChanged += Raise.Event();

                Assert.That(viewModel.Friends.Count, Is.EqualTo(SingleItemCount));
            }
        }

        [Test]
        public void Constructor_StorageUnavailable_DoesNotClaimThereAreNoRequests()
        {
            _requestClient.GetPendingFriendRequestByUserIdAsync(CurrentUserId).Returns(
                Task.FromException<IList<FriendRequest>>(new SocialQueryUnavailableException()));

            using ManageFriendRequestViewModel viewModel = new ManageFriendRequestViewModel(_friendshipSession,
                CreateUiServices());

            Assert.That(viewModel.HasNoPendingRequests, Is.False);
        }

        [Test]
        public void LoadRequestsCommand_StorageUnavailable_KeepsVisibleRequests()
        {
            _requestClient.GetPendingFriendRequestByUserIdAsync(CurrentUserId).Returns(new List<FriendRequest>
            {
                CreateFriendRequest(TargetUserId, CurrentUserId)
            });
            using (var viewModel = new ManageFriendRequestViewModel(_friendshipSession, CreateUiServices()))
            {
                _requestClient.GetPendingFriendRequestByUserIdAsync(CurrentUserId).Returns(
                    Task.FromException<IList<FriendRequest>>(new SocialQueryUnavailableException()));

                viewModel.LoadRequestsCommand.Execute(null);

                Assert.That(viewModel.PendingRequests.Count, Is.EqualTo(SingleItemCount));
            }
        }

        [Test]
        public async Task SendRequestAsync_RefreshUnavailable_KeepsSentRequestsAsync()
        {
            _requestClient.GetSentFriendRequestByUserIdAsync(CurrentUserId).Returns(new List<FriendRequest>
            {
                CreateFriendRequest(CurrentUserId, TargetUserId)
            });
            _requestClient.SendFriendRequestAsync(CurrentUserId, SecondFriendUsername).Returns(
                new FriendshipOperationResult
                {
                    IsSuccess = true
                });
            using (var viewModel = new SendFriendRequestViewModel(CreateUiServices(), _friendshipSession))
            {
                viewModel.Username = SecondFriendUsername;
                _requestClient.GetSentFriendRequestByUserIdAsync(CurrentUserId).Returns(
                    Task.FromException<IList<FriendRequest>>(new SocialQueryUnavailableException()));

                await viewModel.SendRequestAsync();

                Assert.That(viewModel.SentRequests.Count, Is.EqualTo(SingleItemCount));
            }
        }

        private ViewModelUiContext CreateUiServices()
        {
            return new ViewModelUiContext(_navigationService, _dialogService, _logger)
            {
                UserSession = _userSession,
                PlayerProfiles = new PlayerProfileCommandGroup(new PlayerProfileCommandDependencyContext
                {
                    UserSession = _userSession,
                    LobbySession = _lobbySession
                })
            };
        }

        private static FriendRequest CreateFriendRequest(int senderId, int receiverId)
        {
            return new FriendRequest
            {
                SenderUserId = senderId,
                SenderUsername = ResolveUsername(senderId),
                ReceiverUserId = receiverId,
                ReceiverUsername = ResolveUsername(receiverId),
                RequestedAt = DateTime.UtcNow
            };
        }

        private static string ResolveUsername(int userId)
        {
            return userId == CurrentUserId ? CurrentUsername : TargetUsername;
        }

        private static GameInvitation CreateGameInvitation()
        {
            return new GameInvitation
            {
                SenderUserId = TargetUserId,
                SenderUsername = TargetUsername,
                ReceiverUserId = CurrentUserId,
                LobbyCode = LobbyCode,
                TargetMissionCount = FiveMissions,
                CurrentPlayerCount = SingleItemCount,
                PlayerLimit = FourPlayerLimit
            };
        }
    }
}
