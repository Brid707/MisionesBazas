using System;
using System.Threading.Tasks;
using Model.GameServices;
using Model.PlayerProfileService;
using Model.Services;
using Model.Session;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions.Ports;
using ViewModel.Constants;
using ViewModel.Services;
using ViewModel.ViewModels;

namespace Client.ViewModel.Tests.Menu
{
    [TestFixture]
    public sealed class TestsMenuAndWindowViewModels
    {
        private const string RawGameCode = "  ab12c  ";
        private const string TrimmedGameCode = "ab12c";
        private const string UpperGameCode = "AB12C";
        private const string SampleUsername = "captain_one";
        private const string SpanishCultureCode = "es-MX";
        private const string EnglishCultureCode = "en-US";
        private const string DisconnectFailureMessage = "Simulated disconnect failure";

        private const int ActiveUserId = 101;
        private const int DefaultPlayerCount = 4;
        private const int ThreePlayerCount = 3;
        private const int DefaultMissionCount = 5;
        private const int CustomMissionCount = 12;
        private const int DefaultLeaderboardLimit = 20;
        private const int ZeroCount = 0;
        private const int SingleEntryCount = 1;
        private const int FirstPosition = 1;
        private const int SampleTotalXp = 1500;
        private const int SampleLevel = 4;

        private INavigationService _navigationService;
        private IDialogService _dialogService;
        private ILoggerService _logger;
        private IUserSession _userSession;
        private INetworkConnectivityMonitor _networkMonitor;
        private ILobbySession _lobbySession;
        private ILobbyClient _lobbyClient;
        private IFriendshipSession _friendshipSession;
        private IFriendshipClient _friendshipClient;

        [SetUp]
        public void SetUp()
        {
            _navigationService = Substitute.For<INavigationService>();
            _dialogService = Substitute.For<IDialogService>();
            _logger = Substitute.For<ILoggerService>();
            _userSession = Substitute.For<IUserSession>();
            _networkMonitor = Substitute.For<INetworkConnectivityMonitor>();
            _networkMonitor.IsNetworkAvailable.Returns(true);
            _userSession.EnsureActiveUserId().Returns(ActiveUserId);
            _userSession.CurrentUser.Returns(new UserSessionData
            {
                IdUser = ActiveUserId,
                Username = SampleUsername
            });
            _lobbyClient = Substitute.For<ILobbyClient>();
            _lobbySession = Substitute.For<ILobbySession>();
            _lobbySession.Client.Returns(_lobbyClient);
            _friendshipClient = Substitute.For<IFriendshipClient>();
            _friendshipSession = Substitute.For<IFriendshipSession>();
            _friendshipSession.Client.Returns(_friendshipClient);
        }

        [Test]
        public void NormalizedGameCode_PaddedCode_TrimsWhitespace()
        {
            EnterGameCodeViewModel viewModel = new EnterGameCodeViewModel(CreateUiServices(), _lobbySession);

            viewModel.GameCode = RawGameCode;

            Assert.That(viewModel.NormalizedGameCode, Is.EqualTo(TrimmedGameCode));
        }

        [Test]
        public void CloseCommand_EnterGameCodeViewModel_RaisesRequestCloseWithFalse()
        {
            EnterGameCodeViewModel viewModel = new EnterGameCodeViewModel(CreateUiServices(), _lobbySession);
            bool? isDialogConfirmed = null;
            viewModel.RequestClose += (_, args) => isDialogConfirmed = args.IsConfirmed;

            viewModel.CloseCommand.Execute(null);

            Assert.That(isDialogConfirmed, Is.False);
        }

        [Test]
        public void JoinCommand_EmptyGameCode_ShowsEmptyCodeWarning()
        {
            EnterGameCodeViewModel viewModel = new EnterGameCodeViewModel(CreateUiServices(), _lobbySession);
            int shownWarningCode = ZeroCount;
            _dialogService.When(dialog => dialog.ShowWarning(Arg.Any<int>()))
                .Do(callInfo => shownWarningCode = callInfo.Arg<int>());

            viewModel.JoinCommand.Execute(null);

            Assert.That(shownWarningCode, Is.EqualTo(MessageCode.EnterGameCodeEmptyCode));
        }

        [Test]
        public void JoinCommand_NullServerResult_ShowsConnectionFailedError()
        {
            _lobbyClient.JoinLobbyByCodeAsync(UpperGameCode, ActiveUserId)
                .Returns(Task.FromResult<LobbyResult>(null));
            int shownErrorCode = ZeroCount;
            _dialogService.When(dialog => dialog.ShowError(Arg.Any<int>()))
                .Do(callInfo => shownErrorCode = callInfo.Arg<int>());
            EnterGameCodeViewModel viewModel = new EnterGameCodeViewModel(CreateUiServices(), _lobbySession);
            viewModel.GameCode = RawGameCode;

            viewModel.JoinCommand.Execute(null);

            Assert.That(shownErrorCode, Is.EqualTo(MessageCode.ConnectionFailed));
        }

        [TestCase(LobbyFailureReason.LobbyFull, MessageCode.EnterGameCodeLobbyAlreadyFull)]
        [TestCase(LobbyFailureReason.LobbyInProgress, MessageCode.LobbyMatchInProgress)]
        [TestCase(LobbyFailureReason.KickedParticipantReentryDenied, MessageCode.LobbyKickedParticipantReentryDenied)]
        [TestCase(LobbyFailureReason.LobbyNotFound, MessageCode.EnterGameCodeInvalidCode)]
        public void JoinCommand_RejectedWithFailureReason_ShowsExpectedWarning(LobbyFailureReason failureReason,
            int expectedMessageCode)
        {
            _lobbyClient.JoinLobbyByCodeAsync(UpperGameCode, ActiveUserId).Returns(Task.FromResult(new LobbyResult
            {
                IsSuccess = false,
                FailureReason = failureReason
            }));
            int shownWarningCode = ZeroCount;
            _dialogService.When(dialog => dialog.ShowWarning(Arg.Any<int>()))
                .Do(callInfo => shownWarningCode = callInfo.Arg<int>());
            EnterGameCodeViewModel viewModel = new EnterGameCodeViewModel(CreateUiServices(), _lobbySession);
            viewModel.GameCode = RawGameCode;

            viewModel.JoinCommand.Execute(null);

            Assert.That(shownWarningCode, Is.EqualTo(expectedMessageCode));
        }

        [Test]
        public void JoinCommand_SuccessfulJoin_StoresLobbyAndClosesDialogWithTrue()
        {
            Lobby joinedLobby = new Lobby { LobbyCode = UpperGameCode };
            _lobbyClient.JoinLobbyByCodeAsync(UpperGameCode, ActiveUserId).Returns(Task.FromResult(new LobbyResult
            {
                IsSuccess = true,
                Lobby = joinedLobby
            }));
            Lobby storedLobby = null;
            _lobbySession.When(session => session.SetLobby(Arg.Any<Lobby>()))
                .Do(callInfo => storedLobby = callInfo.Arg<Lobby>());
            EnterGameCodeViewModel viewModel = new EnterGameCodeViewModel(CreateUiServices(), _lobbySession);
            viewModel.GameCode = RawGameCode;
            bool? isDialogConfirmed = null;
            viewModel.RequestClose += (_, args) => isDialogConfirmed = args.IsConfirmed;

            viewModel.JoinCommand.Execute(null);

            Assert.That(ReferenceEquals(storedLobby, joinedLobby) && isDialogConfirmed == true, Is.True);
        }

        [Test]
        public void Constructor_GameSettingsWithoutActiveLobby_InitializesDefaultConfiguration()
        {
            GameSettingsViewModel viewModel = new GameSettingsViewModel(CreateUiServices(), _lobbySession);

            bool hasDefaults = viewModel.SelectedPlayerCount == DefaultPlayerCount &&
                viewModel.SelectedMissionCount == DefaultMissionCount && viewModel.IsPrivate && !viewModel.IsPublic;

            Assert.That(hasDefaults, Is.True);
        }

        [Test]
        public void Constructor_GameSettingsWithActiveLobby_LoadsCurrentLobbyConfiguration()
        {
            _lobbySession.CurrentLobby.Returns(new Lobby
            {
                LobbyCode = UpperGameCode,
                PlayerLimit = ThreePlayerCount,
                TargetMissionCount = CustomMissionCount,
                IsPrivate = false
            });

            GameSettingsViewModel viewModel = new GameSettingsViewModel(CreateUiServices(), _lobbySession);

            Assert.That(viewModel.SelectedPlayerCount == ThreePlayerCount &&
                viewModel.SelectedMissionCount == CustomMissionCount && viewModel.IsPublic, Is.True);
        }

        [Test]
        public void ConfirmCommand_CreatingNewLobbySucceeds_StoresLobbyAndClosesWithTrue()
        {
            Lobby createdLobby = new Lobby { LobbyCode = UpperGameCode };
            _lobbyClient.CreateLobbyAsync(ActiveUserId, Arg.Any<LobbySettings>()).Returns(Task.FromResult(
                new LobbyResult { IsSuccess = true, Lobby = createdLobby }));
            Lobby storedLobby = null;
            _lobbySession.When(session => session.SetLobby(Arg.Any<Lobby>()))
                .Do(callInfo => storedLobby = callInfo.Arg<Lobby>());
            GameSettingsViewModel viewModel = new GameSettingsViewModel(CreateUiServices(), _lobbySession);
            bool? isDialogConfirmed = null;
            viewModel.RequestClose += (_, args) => isDialogConfirmed = args.IsConfirmed;

            viewModel.ConfirmCommand.Execute(null);

            Assert.That(ReferenceEquals(storedLobby, createdLobby) && isDialogConfirmed == true, Is.True);
        }

        [Test]
        public void ConfirmCommand_CreatingNewLobbyReturnsNull_ShowsConnectionFailedError()
        {
            _lobbyClient.CreateLobbyAsync(ActiveUserId, Arg.Any<LobbySettings>())
                .Returns(Task.FromResult<LobbyResult>(null));
            int shownErrorCode = ZeroCount;
            _dialogService.When(dialog => dialog.ShowError(Arg.Any<int>()))
                .Do(callInfo => shownErrorCode = callInfo.Arg<int>());
            GameSettingsViewModel viewModel = new GameSettingsViewModel(CreateUiServices(), _lobbySession);

            viewModel.ConfirmCommand.Execute(null);

            Assert.That(shownErrorCode, Is.EqualTo(MessageCode.ConnectionFailed));
        }

        [TestCase(LobbyFailureReason.HostRequired, MessageCode.LobbyHostRequired)]
        [TestCase(LobbyFailureReason.LobbyInProgress, MessageCode.LobbyMatchInProgress)]
        [TestCase(LobbyFailureReason.ValidationFailed, MessageCode.LobbyConfigurationInvalid)]
        public void ConfirmCommand_UpdatingExistingLobbyRejected_ShowsExpectedWarning(LobbyFailureReason failureReason,
            int expectedMessageCode)
        {
            _lobbySession.HasActiveLobby.Returns(true);
            _lobbySession.CurrentLobby.Returns(new Lobby
            {
                LobbyCode = UpperGameCode,
                PlayerLimit = DefaultPlayerCount,
                TargetMissionCount = DefaultMissionCount
            });
            _lobbyClient.UpdateLobbySettingsAsync(UpperGameCode, ActiveUserId, Arg.Any<LobbySettings>())
                .Returns(Task.FromResult(new LobbyResult { IsSuccess = false, FailureReason = failureReason }));
            int shownWarningCode = ZeroCount;
            _dialogService.When(dialog => dialog.ShowWarning(Arg.Any<int>()))
                .Do(callInfo => shownWarningCode = callInfo.Arg<int>());
            GameSettingsViewModel viewModel = new GameSettingsViewModel(CreateUiServices(), _lobbySession);

            viewModel.ConfirmCommand.Execute(null);

            Assert.That(shownWarningCode, Is.EqualTo(expectedMessageCode));
        }

        [Test]
        public void ConfirmCommand_UpdatingExistingLobbySucceeds_UpdatesLobbyAndClosesWithTrue()
        {
            Lobby updatedLobby = new Lobby { LobbyCode = UpperGameCode, TargetMissionCount = CustomMissionCount };
            _lobbySession.HasActiveLobby.Returns(true);
            _lobbySession.CurrentLobby.Returns(new Lobby
            {
                LobbyCode = UpperGameCode,
                PlayerLimit = DefaultPlayerCount,
                TargetMissionCount = DefaultMissionCount
            });
            _lobbyClient.UpdateLobbySettingsAsync(UpperGameCode, ActiveUserId, Arg.Any<LobbySettings>())
                .Returns(Task.FromResult(new LobbyResult { IsSuccess = true, Lobby = updatedLobby }));
            Lobby storedLobby = null;
            _lobbySession.When(session => session.SetLobby(Arg.Any<Lobby>()))
                .Do(callInfo => storedLobby = callInfo.Arg<Lobby>());
            GameSettingsViewModel viewModel = new GameSettingsViewModel(CreateUiServices(), _lobbySession);
            bool? isDialogConfirmed = null;
            viewModel.RequestClose += (_, args) => isDialogConfirmed = args.IsConfirmed;

            viewModel.ConfirmCommand.Execute(null);

            Assert.That(ReferenceEquals(storedLobby, updatedLobby) && isDialogConfirmed == true, Is.True);
        }

        [Test]
        public void ProfileCommand_GameMenuViewModel_NavigatesToProfile()
        {
            int navigatedViewId = ZeroCount;
            _navigationService.When(nav => nav.NavigateTo(Arg.Any<int>()))
                .Do(callInfo => navigatedViewId = callInfo.Arg<int>());
            using GameMenuViewModel viewModel = new GameMenuViewModel(CreateUiServices(), _lobbySession,
                _friendshipSession);

            viewModel.ProfileCommand.Execute(null);

            Assert.That(navigatedViewId == ViewId.Profile && viewModel.Username == SampleUsername, Is.True);
        }

        [Test]
        public void CreateRoomCommand_DialogCreatesActiveLobby_NavigatesToLobby()
        {
            bool hasClearedLobby = false;
            int navigatedViewId = ZeroCount;
            _lobbySession.When(session => session.ClearLobby()).Do(_ => hasClearedLobby = true);
            _lobbySession.HasActiveLobby.Returns(true);
            _navigationService.When(nav => nav.NavigateTo(Arg.Any<int>()))
                .Do(callInfo => navigatedViewId = callInfo.Arg<int>());
            using GameMenuViewModel viewModel = new GameMenuViewModel(CreateUiServices(), _lobbySession,
                _friendshipSession);

            viewModel.CreateRoomCommand.Execute(null);

            Assert.That(hasClearedLobby && navigatedViewId == ViewId.Lobby, Is.True);
        }

        [Test]
        public void SignOutCommand_SignedInUser_ClearsSessionsAndNavigatesToHomeScreen()
        {
            bool hasClearedFriendship = false;
            bool hasClearedUser = false;
            int navigatedViewId = ZeroCount;
            _friendshipClient.UnsubscribeSocialEventsAsync(ActiveUserId).Returns(Task.CompletedTask);
            _friendshipSession.When(session => session.ClearSession()).Do(_ => hasClearedFriendship = true);
            _userSession.When(session => session.ClearSession()).Do(_ => hasClearedUser = true);
            _navigationService.When(nav => nav.NavigateTo(Arg.Any<int>()))
                .Do(callInfo => navigatedViewId = callInfo.Arg<int>());
            using GameMenuViewModel viewModel = new GameMenuViewModel(CreateUiServices(), _lobbySession,
                _friendshipSession);

            viewModel.SignOutCommand.Execute(null);

            Assert.That(hasClearedFriendship && hasClearedUser && navigatedViewId == ViewId.HomeScreen, Is.True);
        }

        [Test]
        public void LoadLeaderboardCommand_WithoutClient_CannotExecute()
        {
            ScoreBoardViewModel viewModel = new ScoreBoardViewModel();

            bool canLoad = viewModel.LoadLeaderboardCommand.CanExecute(null);

            Assert.That(canLoad, Is.False);
        }

        [Test]
        public void LoadLeaderboardCommand_SuccessfulResult_PopulatesRankingsCollection()
        {
            IPlayerProfileClient profileClient = Substitute.For<IPlayerProfileClient>();
            profileClient.GetExperienceLeaderboardAsync(DefaultLeaderboardLimit).Returns(Task.FromResult(
                new PlayerProfileClientResult
                {
                    LeaderboardEntries = new[]
                    {
                        new PlayerLeaderboardEntry
                        {
                            Position = FirstPosition,
                            Username = SampleUsername,
                            TotalXP = SampleTotalXp,
                            Level = SampleLevel
                        }
                    }
                }));
            ScoreBoardViewModel viewModel = new ScoreBoardViewModel(profileClient);

            viewModel.LoadLeaderboardCommand.Execute(null);

            Assert.That(viewModel.Rankings.Count == SingleEntryCount &&
                viewModel.Rankings[ZeroCount].Username == SampleUsername &&
                viewModel.Rankings[ZeroCount].TotalXP == SampleTotalXp, Is.True);
        }

        [Test]
        public void LoadLeaderboardCommand_FailedResult_ShowsLeaderboardLoadError()
        {
            IPlayerProfileClient profileClient = Substitute.For<IPlayerProfileClient>();
            profileClient.GetExperienceLeaderboardAsync(DefaultLeaderboardLimit).Returns(Task.FromResult(
                new PlayerProfileClientResult { FailureReason = PlayerProfileFailureReason.ProfileUnavailable }));
            int shownErrorCode = ZeroCount;
            _dialogService.When(dialog => dialog.ShowError(Arg.Any<int>()))
                .Do(callInfo => shownErrorCode = callInfo.Arg<int>());
            ScoreBoardViewModel viewModel = new ScoreBoardViewModel(profileClient, null, _dialogService);

            viewModel.LoadLeaderboardCommand.Execute(null);

            Assert.That(shownErrorCode, Is.EqualTo(MessageCode.LeaderboardLoadFailed));
        }

        [Test]
        public void SelectSpanishCommand_SelectLanguageViewModel_ChangesLanguageAndClosesDialog()
        {
            ILanguageService languageService = Substitute.For<ILanguageService>();
            string selectedCulture = null;
            languageService.When(service => service.ChangeLanguage(Arg.Any<string>()))
                .Do(callInfo => selectedCulture = callInfo.Arg<string>());
            SelectLanguageViewModel viewModel = new SelectLanguageViewModel(languageService);
            bool hasClosed = false;
            viewModel.CloseRequested += (_, __) => hasClosed = true;

            viewModel.SelectSpanishCommand.Execute(null);

            Assert.That(selectedCulture == SpanishCultureCode && hasClosed, Is.True);
        }

        [Test]
        public void SelectEnglishCommand_SelectLanguageViewModel_ChangesLanguageAndClosesDialog()
        {
            ILanguageService languageService = Substitute.For<ILanguageService>();
            string selectedCulture = null;
            languageService.When(service => service.ChangeLanguage(Arg.Any<string>()))
                .Do(callInfo => selectedCulture = callInfo.Arg<string>());
            SelectLanguageViewModel viewModel = new SelectLanguageViewModel(languageService);
            bool hasClosed = false;
            viewModel.CloseRequested += (_, __) => hasClosed = true;

            viewModel.SelectEnglishCommand.Execute(null);

            Assert.That(selectedCulture == EnglishCultureCode && hasClosed, Is.True);
        }

        [Test]
        public async Task LeaveActiveLobbyBeforeCloseAsync_ActiveLobbyPresent_LeavesAndClearsLobbyAsync()
        {
            _lobbySession.HasActiveLobby.Returns(true);
            _lobbySession.CurrentLobby.Returns(new Lobby { LobbyCode = UpperGameCode });
            bool hasLeftLobby = false;
            bool hasClearedLobby = false;
            _lobbyClient.LeaveLobbyAsync(UpperGameCode, ActiveUserId)
                .Returns(Task.FromResult(new LobbyResult { IsSuccess = true }));
            _lobbyClient.When(client => client.LeaveLobbyAsync(UpperGameCode, ActiveUserId))
                .Do(_ => hasLeftLobby = true);
            _lobbySession.When(session => session.ClearLobby()).Do(_ => hasClearedLobby = true);
            MainWindowViewModel viewModel = new MainWindowViewModel(_logger, _lobbySession, _userSession);

            await viewModel.LeaveActiveLobbyBeforeCloseAsync();

            Assert.That(hasLeftLobby && hasClearedLobby, Is.True);
        }

        [Test]
        public async Task LeaveActiveLobbyBeforeCloseAsync_ClientThrowsTimeout_LogsWarningAndClearsLobbyAsync()
        {
            _lobbySession.HasActiveLobby.Returns(true);
            _lobbySession.CurrentLobby.Returns(new Lobby { LobbyCode = UpperGameCode });
            _lobbyClient.LeaveLobbyAsync(UpperGameCode, ActiveUserId)
                .Returns(_ => Task.FromException<LobbyResult>(new TimeoutException(DisconnectFailureMessage)));
            bool hasLoggedWarning = false;
            bool hasClearedLobby = false;
            _logger.When(log => log.Warning(Arg.Any<string>(), Arg.Any<object[]>())).Do(_ => hasLoggedWarning = true);
            _lobbySession.When(session => session.ClearLobby()).Do(_ => hasClearedLobby = true);
            MainWindowViewModel viewModel = new MainWindowViewModel(_logger, _lobbySession, _userSession);

            await viewModel.LeaveActiveLobbyBeforeCloseAsync();

            Assert.That(hasLoggedWarning && hasClearedLobby, Is.True);
        }

        [Test]
        public async Task LeaveActiveLobbyBeforeCloseAsync_NoActiveLobby_DoesNotClearLobbyAsync()
        {
            _lobbySession.HasActiveLobby.Returns(false);
            bool hasClearedLobby = false;
            _lobbySession.When(session => session.ClearLobby()).Do(_ => hasClearedLobby = true);
            MainWindowViewModel viewModel = new MainWindowViewModel(_logger, _lobbySession, _userSession);

            await viewModel.LeaveActiveLobbyBeforeCloseAsync();

            Assert.That(!viewModel.HasPendingLobbyDisconnect && !hasClearedLobby, Is.True);
        }

        private ViewModelUiContext CreateUiServices()
        {
            return new ViewModelUiContext(_navigationService, _dialogService, _logger)
            {
                UserSession = _userSession,
                NetworkMonitor = _networkMonitor
            };
        }
    }
}
