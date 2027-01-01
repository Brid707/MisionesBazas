using System;
using System.Linq;
using System.Threading.Tasks;
using Model.Services;
using Model.Session;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions.Ports;
using ViewModel.Constants;
using ViewModel.Services;
using ViewModel.ViewModels;

namespace Client.ViewModel.Tests.LobbyRooms
{
    [TestFixture]
    public sealed class TestsLobbyViewModel
    {
        private const string LobbyCode = "LBY14";
        private const string HostUsername = "host_pilot";
        private const string SecondUsername = "second_pilot";
        private const string ThirdUsername = "third_pilot";
        private const string PlayerKickedReason = "Player was kicked by the host.";
        private const string ConnectionLostReason = "ConnectionLost";
        private const string NormalLeaveReason = "Left voluntarily";
        private const string DisbandReason = "Host disconnected";
        private const string ExpectedDefaultMissionsTarget = "5";
        private const string ExpectedUpdatedMissionsTarget = "12";

        private const int HostUserId = 101;
        private const int SecondUserId = 102;
        private const int ThirdUserId = 103;
        private const int FourPlayerLimit = 4;
        private const int FiveMissions = 5;
        private const int TwelveMissions = 12;
        private const byte WaitingLobbyStatus = 1;
        private const int ZeroCount = 0;
        private const int SingleVacantSlotCount = 1;
        private const int ThirdArgIndex = 2;
        private const long FirstStateVersion = 1L;
        private const long SecondStateVersion = 2L;
        private const long ThirdStateVersion = 3L;

        private INavigationService _navigationService;
        private IDialogService _dialogService;
        private ILoggerService _logger;
        private IUserSession _userSession;
        private INetworkConnectivityMonitor _networkMonitor;
        private ILobbySession _lobbySession;
        private ILobbyClient _lobbyClient;
        private IChatModerationPresenter _moderationPresenter;

        [SetUp]
        public void SetUp()
        {
            _navigationService = Substitute.For<INavigationService>();
            _dialogService = Substitute.For<IDialogService>();
            _logger = Substitute.For<ILoggerService>();
            _userSession = Substitute.For<IUserSession>();
            _networkMonitor = Substitute.For<INetworkConnectivityMonitor>();
            _networkMonitor.IsNetworkAvailable.Returns(true);
            _userSession.EnsureActiveUserId().Returns(HostUserId);
            _lobbyClient = Substitute.For<ILobbyClient>();
            _lobbySession = Substitute.For<ILobbySession>();
            _lobbySession.Client.Returns(_lobbyClient);
            _lobbySession.CurrentLobby.Returns(CreateThreePlayerLobby(HostUserId, SecondStateVersion, true));
            _moderationPresenter = Substitute.For<IChatModerationPresenter>();
        }

        [Test]
        public void Constructor_ValidLobbyState_PopulatesPlayersSlotsAndHostDetails()
        {
            using LobbyViewModel viewModel = CreateViewModel();

            bool isPopulated = viewModel.LobbyCode == LobbyCode &&
                viewModel.MissionsTarget == ExpectedDefaultMissionsTarget &&
                viewModel.CurrentLobbyHostUsername == HostUsername &&
                viewModel.MaximumLobbyPlayerCount == FourPlayerLimit &&
                viewModel.VacantLobbyPlayerSlots.Count() == SingleVacantSlotCount;

            Assert.That(isPopulated, Is.True);
        }

        [Test]
        public void CanEditCurrentLobby_LocalPlayerIsHost_ReturnsTrue()
        {
            using LobbyViewModel viewModel = CreateViewModel();

            bool canEdit = viewModel.CanEditCurrentLobby && viewModel.SettingsCommand.CanExecute(null);

            Assert.That(canEdit, Is.True);
        }

        [Test]
        public void CanEditCurrentLobby_LocalPlayerIsNotHost_ReturnsFalse()
        {
            _userSession.EnsureActiveUserId().Returns(SecondUserId);
            using LobbyViewModel viewModel = CreateViewModel();

            bool canEdit = viewModel.CanEditCurrentLobby || viewModel.SettingsCommand.CanExecute(null);

            Assert.That(canEdit, Is.False);
        }

        [Test]
        public void CanStartCurrentLobby_HostWithThreeReadyPlayers_ReturnsTrue()
        {
            using LobbyViewModel viewModel = CreateViewModel();

            bool canStart = viewModel.CanStartCurrentLobby && viewModel.StartGameCommand.CanExecute(null);

            Assert.That(canStart, Is.True);
        }

        [Test]
        public void CanStartCurrentLobby_GuestNotReady_ReturnsFalse()
        {
            _lobbySession.CurrentLobby.Returns(CreateThreePlayerLobby(HostUserId, SecondStateVersion, false));
            using LobbyViewModel viewModel = CreateViewModel();

            bool canStart = viewModel.CanStartCurrentLobby;

            Assert.That(canStart, Is.False);
        }

        [Test]
        public void StartGameCommand_ServerRejectsStart_SetsHasLobbyStartFailureTrue()
        {
            _lobbyClient.IsGameStartedFromLobbyAsync(LobbyCode, HostUserId).Returns(Task.FromResult(false));
            using LobbyViewModel viewModel = CreateViewModel();

            viewModel.StartGameCommand.Execute(null);

            Assert.That(viewModel.HasLobbyStartFailure, Is.True);
        }

        [Test]
        public void StartGameCommand_ServerConfirmsStart_KeepsHasLobbyStartFailureFalse()
        {
            _lobbyClient.IsGameStartedFromLobbyAsync(LobbyCode, HostUserId).Returns(Task.FromResult(true));
            using LobbyViewModel viewModel = CreateViewModel();

            viewModel.StartGameCommand.Execute(null);

            Assert.That(viewModel.HasLobbyStartFailure, Is.False);
        }

        [Test]
        public void ToggleReadyCommand_LocalPlayerTogglesReady_UpdatesStateAndNotifiesClient()
        {
            bool? isReadyStateSent = null;
            _lobbyClient.SetPlayerReadyStatusAsync(LobbyCode, HostUserId, Arg.Any<bool>())
                .Returns(Task.FromResult(true));
            _lobbyClient.When(client => client.SetPlayerReadyStatusAsync(LobbyCode, HostUserId, Arg.Any<bool>()))
                .Do(callInfo => isReadyStateSent = callInfo.Arg<bool>());
            using LobbyViewModel viewModel = CreateViewModel();

            viewModel.ToggleReadyCommand.Execute(null);

            Assert.That(viewModel.IsReady && isReadyStateSent == true, Is.True);
        }

        [Test]
        public void KickPlayerCommand_HostKickingGuest_InvokesKickPlayerOnClient()
        {
            int kickedUserId = ZeroCount;
            _dialogService.IsConfirmationAccepted(MessageCode.LobbyConfirmKickPlayer).Returns(true);
            _lobbyClient.KickPlayerAsync(LobbyCode, HostUserId, Arg.Any<int>())
                .Returns(Task.FromResult(new LobbyResult { IsSuccess = true }));
            _lobbyClient.When(client => client.KickPlayerAsync(LobbyCode, HostUserId, Arg.Any<int>()))
                .Do(callInfo => kickedUserId = callInfo.ArgAt<int>(ThirdArgIndex));
            using LobbyViewModel viewModel = CreateViewModel();
            LobbyPlayerItemViewModel guestPlayer = viewModel.Players.Single(player => player.IdUser == SecondUserId);

            guestPlayer.KickPlayerCommand.Execute(null);

            Assert.That(kickedUserId, Is.EqualTo(SecondUserId));
        }

        [Test]
        public void KickPlayerCommand_ConfirmationRejected_DoesNotKickPlayer()
        {
            int kickedUserId = ZeroCount;
            _dialogService.IsConfirmationAccepted(MessageCode.LobbyConfirmKickPlayer).Returns(false);
            _lobbyClient.When(client => client.KickPlayerAsync(LobbyCode, HostUserId, Arg.Any<int>()))
                .Do(callInfo => kickedUserId = callInfo.ArgAt<int>(ThirdArgIndex));
            using LobbyViewModel viewModel = CreateViewModel();
            LobbyPlayerItemViewModel guestPlayer = viewModel.Players.Single(player => player.IdUser == SecondUserId);

            guestPlayer.KickPlayerCommand.Execute(null);

            Assert.That(kickedUserId, Is.EqualTo(ZeroCount));
        }

        [Test]
        public void StartGameCommand_ServerRejectsStart_ShowsStartFailedWarning()
        {
            int shownWarningCode = ZeroCount;
            _lobbyClient.IsGameStartedFromLobbyAsync(LobbyCode, HostUserId).Returns(Task.FromResult(false));
            _dialogService.When(dialog => dialog.ShowWarning(Arg.Any<int>()))
                .Do(callInfo => shownWarningCode = callInfo.Arg<int>());
            using LobbyViewModel viewModel = CreateViewModel();

            viewModel.StartGameCommand.Execute(null);

            Assert.That(shownWarningCode, Is.EqualTo(MessageCode.LobbyStartFailed));
        }

        [Test]
        public void LobbyDisbanded_ServerEventRaised_ShowsDisbandedWarning()
        {
            int shownWarningCode = ZeroCount;
            _dialogService.When(dialog => dialog.ShowWarning(Arg.Any<int>()))
                .Do(callInfo => shownWarningCode = callInfo.Arg<int>());
            using LobbyViewModel viewModel = CreateViewModel();

            _lobbyClient.LobbyDisbanded += Raise.EventWith(new LobbyDisbandedEventArgs(DisbandReason));

            Assert.That(shownWarningCode, Is.EqualTo(MessageCode.LobbyDisbanded));
        }

        [Test]
        public void StartGameCommand_ConnectionLostWhileStarting_DoesNotShowStartFailedWarning()
        {
            int shownWarningCode = ZeroCount;
            TaskCompletionSource<bool> pendingStart = new TaskCompletionSource<bool>();
            _lobbyClient.IsGameStartedFromLobbyAsync(LobbyCode, HostUserId).Returns(pendingStart.Task);
            _dialogService.When(dialog => dialog.ShowWarning(Arg.Any<int>()))
                .Do(callInfo => shownWarningCode = callInfo.Arg<int>());
            using LobbyViewModel viewModel = CreateViewModel();

            viewModel.StartGameCommand.Execute(null);
            _lobbyClient.ConnectionErrorOccurred += Raise.EventWith(
                new ConnectionErrorEventArgs(AuthenticationErrorType.CommunicationError));
            pendingStart.SetResult(false);

            Assert.That(shownWarningCode, Is.EqualTo(ZeroCount));
        }

        [Test]
        public void LobbyStateChanged_NewerVersionWithDifferentHost_UpdatesTargetAndFlagsHostChanged()
        {
            using LobbyViewModel viewModel = CreateViewModel();
            Lobby updatedLobby = CreateThreePlayerLobby(SecondUserId, ThirdStateVersion, true);
            updatedLobby.TargetMissionCount = TwelveMissions;

            _lobbyClient.LobbyStateChanged += Raise.EventWith(new LobbyStateChangedEventArgs(updatedLobby));

            Assert.That(viewModel.HasLobbyHostChanged &&
                viewModel.MissionsTarget == ExpectedUpdatedMissionsTarget &&
                viewModel.CurrentLobbyHostUsername == SecondUsername, Is.True);
        }

        [Test]
        public void LobbyStateChanged_StaleVersion_IgnoresUpdate()
        {
            using LobbyViewModel viewModel = CreateViewModel();
            Lobby staleLobby = CreateThreePlayerLobby(SecondUserId, FirstStateVersion, true);
            staleLobby.TargetMissionCount = TwelveMissions;

            _lobbyClient.LobbyStateChanged += Raise.EventWith(new LobbyStateChangedEventArgs(staleLobby));

            Assert.That(!viewModel.HasLobbyHostChanged &&
                viewModel.MissionsTarget == ExpectedDefaultMissionsTarget, Is.True);
        }

        [Test]
        public void GameStarted_ServerEventRaised_NavigatesToGameMatch()
        {
            int navigatedViewId = ZeroCount;
            _navigationService.When(nav => nav.NavigateTo(Arg.Any<int>()))
                .Do(callInfo => navigatedViewId = callInfo.Arg<int>());
            using LobbyViewModel viewModel = CreateViewModel();

            _lobbyClient.GameStarted += Raise.EventWith(new GameStartedEventArgs(FiveMissions));

            Assert.That(navigatedViewId, Is.EqualTo(ViewId.GameMatch));
        }

        [Test]
        public void PlayerLeft_LocalPlayerKicked_ClearsLobbyShowsNoticeAndNavigatesToMenu()
        {
            bool hasClearedLobby = false;
            int shownInfoCode = ZeroCount;
            int navigatedViewId = ZeroCount;
            _lobbySession.When(session => session.ClearLobby()).Do(_ => hasClearedLobby = true);
            _dialogService.When(dialog => dialog.ShowInformation(Arg.Any<int>()))
                .Do(callInfo => shownInfoCode = callInfo.Arg<int>());
            _navigationService.When(nav => nav.NavigateTo(Arg.Any<int>()))
                .Do(callInfo => navigatedViewId = callInfo.Arg<int>());
            using LobbyViewModel viewModel = CreateViewModel();

            _lobbyClient.PlayerLeft += Raise.EventWith(new PlayerLeftEventArgs(HostUserId, PlayerKickedReason));

            Assert.That(hasClearedLobby && shownInfoCode == MessageCode.LobbyKickedNotice &&
                navigatedViewId == ViewId.GameMenu, Is.True);
        }

        [Test]
        public void PlayerLeft_LocalPlayerExpired_ClearsLobbyShowsNoticeAndNavigatesToMenu()
        {
            bool hasClearedLobby = false;
            int shownInfoCode = ZeroCount;
            int navigatedViewId = ZeroCount;
            _lobbySession.When(session => session.ClearLobby()).Do(_ => hasClearedLobby = true);
            _dialogService.When(dialog => dialog.ShowInformation(Arg.Any<int>()))
                .Do(callInfo => shownInfoCode = callInfo.Arg<int>());
            _navigationService.When(nav => nav.NavigateTo(Arg.Any<int>()))
                .Do(callInfo => navigatedViewId = callInfo.Arg<int>());
            using LobbyViewModel viewModel = CreateViewModel();

            _lobbyClient.PlayerLeft += Raise.EventWith(new PlayerLeftEventArgs(HostUserId, ConnectionLostReason));

            Assert.That(hasClearedLobby && shownInfoCode == MessageCode.MatchDisconnectedTimeout &&
                navigatedViewId == ViewId.GameMenu, Is.True);
        }

        [Test]
        public void PlayerLeft_OtherPlayerExpired_KeepsLocalPlayerInLobby()
        {
            bool hasClearedLobby = false;
            _lobbySession.When(session => session.ClearLobby()).Do(_ => hasClearedLobby = true);
            using LobbyViewModel viewModel = CreateViewModel();

            _lobbyClient.PlayerLeft += Raise.EventWith(new PlayerLeftEventArgs(SecondUserId, ConnectionLostReason));

            Assert.That(hasClearedLobby, Is.False);
        }

        [Test]
        public void ProfileCommand_GameStartsWhileProfileIsOpen_NavigatesToGameMatch()
        {
            int navigatedViewId = ZeroCount;
            _navigationService.When(nav => nav.NavigateTo(Arg.Any<int>()))
                .Do(callInfo => navigatedViewId = callInfo.Arg<int>());
            using LobbyViewModel viewModel = CreateViewModel();

            viewModel.ProfileCommand.Execute(null);
            _lobbyClient.GameStarted += Raise.EventWith(new GameStartedEventArgs(FiveMissions));

            Assert.That(navigatedViewId, Is.EqualTo(ViewId.GameMatch));
        }

        [Test]
        public void LobbyCleared_NetworkLostAfterwards_DoesNotReportFailure()
        {
            using LobbyViewModel viewModel = CreateViewModel();

            _lobbySession.LobbyCleared += Raise.Event();
            _networkMonitor.NetworkAvailabilityChanged += Raise.Event<System.EventHandler<bool>>(_networkMonitor,
                false);

            Assert.That(viewModel.HasLobbyConnectionFailure, Is.False);
        }

        [Test]
        public void GameStarted_NetworkLostAfterwards_DoesNotReportFailure()
        {
            using LobbyViewModel viewModel = CreateViewModel();

            _lobbyClient.GameStarted += Raise.EventWith(new GameStartedEventArgs(FiveMissions));
            _networkMonitor.NetworkAvailabilityChanged += Raise.Event<System.EventHandler<bool>>(_networkMonitor,
                false);

            Assert.That(viewModel.HasLobbyConnectionFailure, Is.False);
        }

        [Test]
        public void PlayerLeft_LocalPlayerNormalLeaveReason_DoesNotShowKickedNotice()
        {
            bool hasShownInfo = false;
            _dialogService.When(dialog => dialog.ShowInformation(Arg.Any<int>())).Do(_ => hasShownInfo = true);
            using LobbyViewModel viewModel = CreateViewModel();

            _lobbyClient.PlayerLeft += Raise.EventWith(new PlayerLeftEventArgs(HostUserId, NormalLeaveReason));

            Assert.That(hasShownInfo, Is.False);
        }

        [Test]
        public void LobbyDisbanded_ServerEventRaised_ClearsLobbyAndNavigatesToGameMenu()
        {
            bool hasClearedLobby = false;
            int navigatedViewId = ZeroCount;
            _lobbySession.When(session => session.ClearLobby()).Do(_ => hasClearedLobby = true);
            _navigationService.When(nav => nav.NavigateTo(Arg.Any<int>()))
                .Do(callInfo => navigatedViewId = callInfo.Arg<int>());
            using LobbyViewModel viewModel = CreateViewModel();

            _lobbyClient.LobbyDisbanded += Raise.EventWith(new LobbyDisbandedEventArgs(DisbandReason));

            Assert.That(hasClearedLobby && navigatedViewId == ViewId.GameMenu, Is.True);
        }

        [Test]
        public void ConnectionErrorOccurred_ServerEventRaised_MarksFailureAndNavigatesToGameMenu()
        {
            int shownErrorCode = ZeroCount;
            int navigatedViewId = ZeroCount;
            _dialogService.When(dialog => dialog.ShowError(Arg.Any<int>()))
                .Do(callInfo => shownErrorCode = callInfo.Arg<int>());
            _navigationService.When(nav => nav.NavigateTo(Arg.Any<int>()))
                .Do(callInfo => navigatedViewId = callInfo.Arg<int>());
            using LobbyViewModel viewModel = CreateViewModel();

            _lobbyClient.ConnectionErrorOccurred += Raise.EventWith(
                new ConnectionErrorEventArgs(AuthenticationErrorType.CommunicationError));

            Assert.That(viewModel.HasLobbyConnectionFailure &&
                shownErrorCode == MessageCode.LobbyConnectionLost &&
                navigatedViewId == ViewId.GameMenu, Is.True);
        }

        [Test]
        public void BackCommand_ActiveLobby_LeavesOnServerClearsSessionAndNavigatesToGameMenu()
        {
            bool hasLeftOnServer = false;
            bool hasClearedLobby = false;
            int navigatedViewId = ZeroCount;
            _lobbyClient.LeaveLobbyAsync(LobbyCode, HostUserId)
                .Returns(Task.FromResult(new LobbyResult { IsSuccess = true }));
            _lobbyClient.When(client => client.LeaveLobbyAsync(LobbyCode, HostUserId))
                .Do(_ => hasLeftOnServer = true);
            _lobbySession.When(session => session.ClearLobby()).Do(_ => hasClearedLobby = true);
            _navigationService.When(nav => nav.NavigateTo(Arg.Any<int>()))
                .Do(callInfo => navigatedViewId = callInfo.Arg<int>());
            using LobbyViewModel viewModel = CreateViewModel();

            viewModel.BackCommand.Execute(null);

            Assert.That(hasLeftOnServer && hasClearedLobby && navigatedViewId == ViewId.GameMenu, Is.True);
        }

        [Test]
        public void ProfileAndSettingsCommands_HostUser_NavigateToProfileAndShowSettingsDialog()
        {
            int navigatedViewId = ZeroCount;
            int shownDialogId = ZeroCount;
            _navigationService.When(nav => nav.NavigateTo(Arg.Any<int>()))
                .Do(callInfo => navigatedViewId = callInfo.Arg<int>());
            _navigationService.When(nav => nav.ShowDialog(Arg.Any<int>()))
                .Do(callInfo => shownDialogId = callInfo.Arg<int>());
            using LobbyViewModel viewModel = CreateViewModel();

            viewModel.ProfileCommand.Execute(null);
            viewModel.SettingsCommand.Execute(null);

            Assert.That(navigatedViewId == ViewId.Profile && shownDialogId == ViewId.GameSettingsDialog, Is.True);
        }

        [Test]
        public void Constructor_NetworkUnavailable_ReportsConnectionFailure()
        {
            _networkMonitor.IsNetworkAvailable.Returns(false);

            using LobbyViewModel viewModel = CreateViewModel();

            Assert.That(viewModel.HasLobbyConnectionFailure, Is.True);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void NetworkAvailabilityChanged_ActiveLobby_ReportsFailureOnlyWhenLost(bool isAvailable)
        {
            using LobbyViewModel viewModel = CreateViewModel();

            _networkMonitor.NetworkAvailabilityChanged += Raise.Event<System.EventHandler<bool>>(_networkMonitor,
                isAvailable);

            Assert.That(viewModel.HasLobbyConnectionFailure, Is.EqualTo(!isAvailable));
        }

        private LobbyViewModel CreateViewModel()
        {
            ViewModelUiContext uiServices = new ViewModelUiContext(_navigationService, _dialogService, _logger)
            {
                UserSession = _userSession,
                NetworkMonitor = _networkMonitor
            };
            return new LobbyViewModel(uiServices, _lobbySession, _moderationPresenter);
        }

        private static Lobby CreateThreePlayerLobby(int hostUserId, long stateVersion, bool areGuestsReady)
        {
            return new Lobby
            {
                LobbyCode = LobbyCode,
                HostUserId = hostUserId,
                PlayerLimit = FourPlayerLimit,
                TargetMissionCount = FiveMissions,
                Status = WaitingLobbyStatus,
                StateVersion = stateVersion,
                IsChatSendingAvailable = true,
                Players = new[]
                {
                    new LobbyPlayer
                    {
                        IdUser = HostUserId,
                        Username = HostUsername,
                        IsHost = hostUserId == HostUserId,
                        IsReady = hostUserId != HostUserId && areGuestsReady
                    },
                    new LobbyPlayer
                    {
                        IdUser = SecondUserId,
                        Username = SecondUsername,
                        IsHost = hostUserId == SecondUserId,
                        IsReady = hostUserId != SecondUserId && areGuestsReady
                    },
                    new LobbyPlayer
                    {
                        IdUser = ThirdUserId,
                        Username = ThirdUsername,
                        IsHost = hostUserId == ThirdUserId,
                        IsReady = hostUserId != ThirdUserId && areGuestsReady
                    }
                }
            };
        }
    }
}
