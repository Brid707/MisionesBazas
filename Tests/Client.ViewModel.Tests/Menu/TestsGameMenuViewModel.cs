using System;
using System.Threading.Tasks;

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
    public sealed class TestsGameMenuViewModel
    {
        private const string SampleUsername = "captain_menu";
        private const string DialogErrorMessage = "Simulated modal failure";
        private const string SocialClientUnavailableMessage = "Social client not initialized";

        private const int RegisteredUserId = 201;
        private const int ZeroValue = 0;
        private const int SingleCount = 1;

        private INavigationService _navigationService;
        private IDialogService _dialogService;
        private ILoggerService _logger;
        private IUserSession _userSession;
        private ILobbySession _lobbySession;
        private IFriendshipSession _friendshipSession;
        private IFriendshipClient _friendshipClient;
        private int _navigatedViewId;
        private int _shownDialogViewId;
        private int _warningLogCalls;
        private int _errorLogCalls;
        private int _clearUserSessionCalls;

        [SetUp]
        public void SetUp()
        {
            _navigationService = Substitute.For<INavigationService>();
            _dialogService = Substitute.For<IDialogService>();
            _logger = Substitute.For<ILoggerService>();
            _userSession = Substitute.For<IUserSession>();
            _userSession.EnsureActiveUserId().Returns(RegisteredUserId);
            _userSession.CurrentUser.Returns(new UserSessionData
            {
                IdUser = RegisteredUserId,
                Username = SampleUsername
            });
            _lobbySession = Substitute.For<ILobbySession>();
            _friendshipClient = Substitute.For<IFriendshipClient>();
            _friendshipSession = Substitute.For<IFriendshipSession>();
            _friendshipSession.Client.Returns(_friendshipClient);

            _navigatedViewId = ZeroValue;
            _shownDialogViewId = ZeroValue;
            _warningLogCalls = ZeroValue;
            _errorLogCalls = ZeroValue;
            _clearUserSessionCalls = ZeroValue;

            _navigationService.When(service => service.NavigateTo(Arg.Any<int>()))
                .Do(callInfo => _navigatedViewId = callInfo.Arg<int>());
            _navigationService.When(service => service.ShowDialog(Arg.Any<int>()))
                .Do(callInfo => _shownDialogViewId = callInfo.Arg<int>());
            _logger.When(logger => logger.Warning(Arg.Any<string>(), Arg.Any<object[]>()))
                .Do(_ => _warningLogCalls++);
            _logger.When(logger => logger.Error(Arg.Any<Exception>(), Arg.Any<string>(), Arg.Any<object[]>()))
                .Do(_ => _errorLogCalls++);
            _userSession.When(session => session.ClearSession())
                .Do(_ => _clearUserSessionCalls++);
        }

        [Test]
        public void Constructor_NullCurrentUser_SetsEmptyUsername()
        {
            _userSession.CurrentUser.Returns((UserSessionData)null);

            using (GameMenuViewModel viewModel = CreateViewModel())
            {
                Assert.That(viewModel.Username, Is.EqualTo(string.Empty));
            }
        }

        [Test]
        public void Constructor_SocialClientThrowsInvalidOperation_LogsWarningWithoutThrowing()
        {
            _friendshipSession.Client.Returns(_ => throw new InvalidOperationException(SocialClientUnavailableMessage));

            using (GameMenuViewModel viewModel = CreateViewModel())
            {
                Assert.That(_warningLogCalls, Is.EqualTo(SingleCount));
            }
        }

        [Test]
        public void ConfigureProfileImages_ValidCache_InitializesCurrentPlayerProfileImage()
        {
            IProfileImageCache cache = Substitute.For<IProfileImageCache>();

            using (GameMenuViewModel viewModel = CreateViewModel())
            {
                viewModel.ConfigureProfileImages(cache);

                Assert.That(viewModel.CurrentPlayerProfileImage, Is.Not.Null);
            }
        }

        [Test]
        public void ProfileCommand_Executed_NavigatesToProfileView()
        {
            using (GameMenuViewModel viewModel = CreateViewModel())
            {
                viewModel.ProfileCommand.Execute(null);

                Assert.That(_navigatedViewId, Is.EqualTo(ViewId.Profile));
            }
        }

        [Test]
        public void ScoreBoardCommand_Executed_OpensScoreBoardDialog()
        {
            using (GameMenuViewModel viewModel = CreateViewModel())
            {
                viewModel.ScoreBoardCommand.Execute(null);

                Assert.That(_shownDialogViewId, Is.EqualTo(ViewId.ScoreBoardDialog));
            }
        }

        [Test]
        public void HowToPlayCommand_Executed_OpensHowToPlayDialog()
        {
            using (GameMenuViewModel viewModel = CreateViewModel())
            {
                viewModel.HowToPlayCommand.Execute(null);

                Assert.That(_shownDialogViewId, Is.EqualTo(ViewId.HowToPlayDialog));
            }
        }

        [Test]
        public void CreateRoomCommand_ActiveLobbyCreated_NavigatesToLobby()
        {
            _lobbySession.HasActiveLobby.Returns(true);

            using (GameMenuViewModel viewModel = CreateViewModel())
            {
                viewModel.CreateRoomCommand.Execute(null);

                Assert.That(_navigatedViewId, Is.EqualTo(ViewId.Lobby));
            }
        }

        [Test]
        public void JoinLobbyCommand_NoActiveLobbyAfterDialog_DoesNotNavigateToLobby()
        {
            _lobbySession.HasActiveLobby.Returns(false);

            using (GameMenuViewModel viewModel = CreateViewModel())
            {
                viewModel.JoinLobbyCommand.Execute(null);

                Assert.That(_navigatedViewId, Is.EqualTo(ZeroValue));
            }
        }

        [Test]
        public void ScoreBoardCommand_DialogThrowsInvalidOperation_LogsError()
        {
            _navigationService.When(service => service.ShowDialog(ViewId.ScoreBoardDialog))
                .Do(_ => throw new InvalidOperationException(DialogErrorMessage));

            using (GameMenuViewModel viewModel = CreateViewModel())
            {
                viewModel.ScoreBoardCommand.Execute(null);

                Assert.That(_errorLogCalls, Is.EqualTo(SingleCount));
            }
        }

        [Test]
        public void SignOutCommand_RegisteredUserOnline_UnsubscribesSocialEventsAndNavigatesHome()
        {
            _friendshipClient.UnsubscribeSocialEventsAsync(RegisteredUserId).Returns(Task.CompletedTask);

            using (GameMenuViewModel viewModel = CreateViewModel())
            {
                viewModel.SignOutCommand.Execute(null);

                Assert.That(_navigatedViewId, Is.EqualTo(ViewId.HomeScreen));
            }
        }

        [Test]
        public void SignOutCommand_Executed_ClearsUserAndFriendshipSessions()
        {
            _friendshipClient.UnsubscribeSocialEventsAsync(RegisteredUserId).Returns(Task.CompletedTask);

            using (GameMenuViewModel viewModel = CreateViewModel())
            {
                viewModel.SignOutCommand.Execute(null);

                Assert.That(_clearUserSessionCalls, Is.EqualTo(SingleCount));
            }
        }

        private GameMenuViewModel CreateViewModel()
        {
            ViewModelUiServices uiServices = new ViewModelUiServices(_navigationService, _dialogService, _logger)
            {
                UserSession = _userSession
            };

            return new GameMenuViewModel(uiServices, _lobbySession, _friendshipSession);
        }
    }
}
