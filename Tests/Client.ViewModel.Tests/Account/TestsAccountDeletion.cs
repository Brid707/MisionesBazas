using System;
using System.Linq;
using System.Threading.Tasks;
using Model.Services;
using Model.Session;
using NSubstitute;
using NUnit.Framework;
using ViewModel.Models;
using ViewModel.Services;
using ViewModel.ViewModels;

namespace Client.ViewModel.Tests
{
    [TestFixture]
    public sealed class TestsAccountDeletion
    {
        private const string SessionToken = "fixture-session";
        private const string ValidPassword = "fixture-password";
        private const string ResultUnconfirmedResourceKey = "AccountDeletion_Error_ResultUnconfirmed";
        private const int AuthenticatedUserId = 7;
        private const int GuestUserId = -1;

        private AccountDeletionUiDependencyContext _dependencies;
        private AccountDeletionViewModel _model;
        private TaskCompletionSource<AccountDeletionStatus> _completion;

        [SetUp]
        public void SetUp()
        {
            _completion = new TaskCompletionSource<AccountDeletionStatus>();
            _dependencies = new AccountDeletionUiDependencyContext
            {
                Client = Substitute.For<IAccountDeletionClient>(),
                UserSession = Substitute.For<IUserSession>(),
                FriendshipSession = Substitute.For<IFriendshipSession>(),
                LobbySession = Substitute.For<ILobbySession>(),
                Navigation = Substitute.For<IAccountExitNavigation>()
            };
            _dependencies.UserSession.CurrentUser.Returns(new UserSessionData
            {
                IdUser = AuthenticatedUserId,
                AccountSessionToken = SessionToken
            });
            _dependencies.Client.DeleteOwnAccountAsync(Arg.Any<string>(), Arg.Any<string>()).Returns(_completion.Task);
            _model = new AccountDeletionViewModel(_dependencies)
            {
                CurrentPassword = ValidPassword
            };
        }

        [Test]
        public async Task ConfirmDeletionAsync_ConfirmedDeletion_ClearsSocialSessionAsync()
        {
            _completion.SetResult(AccountDeletionStatus.Deleted);

            await _model.ConfirmDeletionAsync();

            Assert.That(_dependencies.FriendshipSession.ReceivedCalls().Count(call =>
                call.GetMethodInfo().Name == nameof(IFriendshipSession.ClearSession)), Is.EqualTo(1));
        }

        [Test]
        public async Task ConfirmDeletionAsync_ConfirmedDeletion_ClearsLobbyAsync()
        {
            _completion.SetResult(AccountDeletionStatus.Deleted);

            await _model.ConfirmDeletionAsync();

            Assert.That(_dependencies.LobbySession.ReceivedCalls().Count(call =>
                call.GetMethodInfo().Name == nameof(ILobbySession.ClearLobby)), Is.EqualTo(1));
        }

        [Test]
        public async Task ConfirmDeletionAsync_PendingRequest_DisablesSecondSubmissionAsync()
        {
            Task requestTask = _model.ConfirmDeletionAsync();

            await _model.ConfirmDeletionAsync();
            _completion.SetResult(AccountDeletionStatus.InvalidPassword);
            await requestTask;

            Assert.That(_dependencies.Client.ReceivedCalls().Count(), Is.EqualTo(1));
        }

        [Test]
        public async Task ConfirmDeletionAsync_UnconfirmedResult_DoesNotResubmitAsync()
        {
            _completion.SetResult(AccountDeletionStatus.ResultUnconfirmed);
            await _model.ConfirmDeletionAsync();
            _model.CurrentPassword = ValidPassword;

            await _model.ConfirmDeletionAsync();

            Assert.That(_dependencies.Client.ReceivedCalls().Count(), Is.EqualTo(1));
        }

        [TestCase(AccountDeletionStatus.InvalidPassword)]
        [TestCase(AccountDeletionStatus.ActiveParticipation)]
        [TestCase(AccountDeletionStatus.Unavailable)]
        public async Task ConfirmDeletionAsync_RejectedRequest_PreservesSessionAsync(AccountDeletionStatus status)
        {
            _completion.SetResult(status);

            await _model.ConfirmDeletionAsync();

            Assert.That(_dependencies.UserSession.ReceivedCalls().Any(call =>
                call.GetMethodInfo().Name == nameof(IUserSession.ClearSession)), Is.False);
        }

        [Test]
        public async Task ConfirmDeletionAsync_UnconfirmedResult_UsesHonestFeedbackAsync()
        {
            _completion.SetResult(AccountDeletionStatus.ResultUnconfirmed);

            await _model.ConfirmDeletionAsync();

            Assert.That(_model.FeedbackResourceKey, Is.EqualTo(ResultUnconfirmedResourceKey));
        }

        [Test]
        public async Task ConfirmDeletionAsync_StartedRequest_ClearsPasswordAsync()
        {
            Task requestTask = _model.ConfirmDeletionAsync();
            string retainedPassword = _model.CurrentPassword;

            _completion.SetResult(AccountDeletionStatus.InvalidPassword);
            await requestTask;

            Assert.That(retainedPassword, Is.Empty);
        }

        [Test]
        public void ConfirmCommand_GuestSession_IsDisabled()
        {
            _dependencies.UserSession.CurrentUser.Returns(new UserSessionData
            {
                IdUser = GuestUserId
            });

            bool canDelete = _model.ConfirmCommand.CanExecute(null);

            Assert.That(canDelete, Is.False);
        }

        [Test]
        public async Task ConfirmDeletionAsync_ConfirmedDeletion_InvalidatesOwnCachedDataAsync()
        {
            _completion.SetResult(AccountDeletionStatus.Deleted);

            await _model.ConfirmDeletionAsync();

            Assert.That(_dependencies.FriendshipSession.ReceivedCalls().Count(call =>
                call.GetMethodInfo().Name == nameof(IAccountAvailability.RecordAccountDeleted) &&
                (int)call.GetArguments()[0] == AuthenticatedUserId), Is.EqualTo(1));
        }

        [Test]
        public async Task ConfirmDeletionAsync_ConfirmedDeletion_RequestsPrivateHistoryRemovalAsync()
        {
            _completion.SetResult(AccountDeletionStatus.Deleted);

            await _model.ConfirmDeletionAsync();

            Assert.That(_dependencies.Navigation.ReceivedCalls().Count(call =>
                call.GetMethodInfo().Name == nameof(IAccountExitNavigation.ReturnHomeAndClearHistory)), Is.EqualTo(1));
        }

        [Test]
        public async Task Dispose_UnconfirmedResult_ReturnsHomeAsync()
        {
            _completion.SetResult(AccountDeletionStatus.ResultUnconfirmed);
            await _model.ConfirmDeletionAsync();

            _model.Dispose();

            Assert.That(_dependencies.Navigation.ReceivedCalls().Count(call =>
                call.GetMethodInfo().Name == nameof(IAccountExitNavigation.ReturnHomeAndClearHistory)), Is.EqualTo(1));
        }

        [Test]
        public void Dispose_ConfiguredClient_ReleasesClient()
        {
            _model.Dispose();

            Assert.That(_dependencies.Client.ReceivedCalls().Count(call =>
                call.GetMethodInfo().Name == nameof(IDisposable.Dispose)), Is.EqualTo(1));
        }
    }
}
