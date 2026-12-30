using System.Threading.Tasks;
using Model.GameServices;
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
    public sealed class TestsHomeScreenViewModel
    {
        private const int GuestUserId = -15;
        private const string GuestToken = "guest-token";
        private const string ExpectedGuestUsername = "Guest_0015";

        private INavigationService _navigationService;
        private IDialogService _dialogService;
        private IUserSession _userSession;
        private IGuestSessionClient _guestSessionClient;
        private HomeScreenViewModel _viewModel;

        [SetUp]
        public void SetUp()
        {
            _navigationService = Substitute.For<INavigationService>();
            _dialogService = Substitute.For<IDialogService>();
            _userSession = Substitute.For<IUserSession>();
            _guestSessionClient = Substitute.For<IGuestSessionClient>();
            var uiServices = new ViewModelUiContext(_navigationService, _dialogService,
                Substitute.For<ILoggerService>())
            {
                UserSession = _userSession
            };
            _viewModel = new HomeScreenViewModel(uiServices, _guestSessionClient);
        }

        [Test]
        public void GuestCommand_IdentityAssigned_NavigatesToGameMenu()
        {
            ConfigureServerResponse(CreateGuest());

            _viewModel.GuestCommand.Execute(null);

            Assert.That(() => _navigationService.Received().NavigateTo(ViewId.GameMenu), Throws.Nothing);
        }

        [Test]
        public void GuestCommand_IdentityAssigned_StoresIdentityInSession()
        {
            ConfigureServerResponse(CreateGuest());

            _viewModel.GuestCommand.Execute(null);

            Assert.That(() => _userSession.Received().SetUser(Arg.Is<UserSessionData>(user =>
                user.IdUser == GuestUserId && user.GuestSessionToken == GuestToken)), Throws.Nothing);
        }

        [Test]
        public void GuestCommand_IdentityWithServerUsername_StoresUsernameInSession()
        {
            ConfigureServerResponse(CreateGuest());

            _viewModel.GuestCommand.Execute(null);

            Assert.That(() => _userSession.Received().SetUser(Arg.Is<UserSessionData>(user =>
                user.Username == ExpectedGuestUsername)), Throws.Nothing);
        }

        [Test]
        public void GuestCommand_IdentityWithoutServerUsername_StoresEmptyUsername()
        {
            ConfigureServerResponse(new User { IdUser = GuestUserId, AccountSessionToken = GuestToken });

            _viewModel.GuestCommand.Execute(null);

            Assert.That(() => _userSession.Received().SetUser(Arg.Is<UserSessionData>(user =>
                user.Username == string.Empty)), Throws.Nothing);
        }

        [Test]
        public void GuestCommand_NoServerResponse_DoesNotNavigate()
        {
            ConfigureServerResponse(null);

            _viewModel.GuestCommand.Execute(null);

            Assert.That(() => _navigationService.DidNotReceive().NavigateTo(Arg.Any<int>()), Throws.Nothing);
        }

        [Test]
        public void GuestCommand_NoServerResponse_ShowsConnectionFailedError()
        {
            ConfigureServerResponse(null);

            _viewModel.GuestCommand.Execute(null);

            Assert.That(() => _dialogService.Received().ShowError(MessageCode.ConnectionFailed), Throws.Nothing);
        }

        [Test]
        public void GuestCommand_NoServerResponse_KeepsSessionUnchanged()
        {
            ConfigureServerResponse(null);

            _viewModel.GuestCommand.Execute(null);

            Assert.That(() => _userSession.DidNotReceive().SetUser(Arg.Any<UserSessionData>()), Throws.Nothing);
        }

        [Test]
        public void LoginCommand_GuestIdentityPending_CannotExecute()
        {
            var pendingResponse = new TaskCompletionSource<User>();
            _guestSessionClient.StartGuestSessionAsync().Returns(pendingResponse.Task);

            _viewModel.GuestCommand.Execute(null);

            Assert.That(_viewModel.LoginCommand.CanExecute(null), Is.False);
        }

        [Test]
        public void GuestCommand_PreviousRequestFailed_CanExecuteAgain()
        {
            ConfigureServerResponse(null);

            _viewModel.GuestCommand.Execute(null);

            Assert.That(_viewModel.GuestCommand.CanExecute(null), Is.True);
        }

        private void ConfigureServerResponse(User guest)
        {
            _guestSessionClient.StartGuestSessionAsync().Returns(Task.FromResult(guest));
        }

        private static User CreateGuest()
        {
            return new User
            {
                IdUser = GuestUserId,
                Username = ExpectedGuestUsername,
                AccountSessionToken = GuestToken
            };
        }
    }
}
