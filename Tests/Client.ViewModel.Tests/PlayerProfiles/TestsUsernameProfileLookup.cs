using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Model.IFriendsRequestService;
using Model.PlayerProfileService;
using Model.Services;
using Model.Session;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions.Ports;
using ViewModel.Constants;
using ViewModel.Models;
using ViewModel.Services;
using ViewModel.ViewModels;

namespace Client.ViewModel.Tests
{
    [TestFixture]
    public sealed class TestsUsernameProfileLookup
    {
        private IDialogService _dialogs;
        private IPlayerProfileClient _profileClient;
        private IPlayerProfileNavigation _navigation;
        private IUserSession _userSession;
        private PlayerProfileCommandGroup _commands;

        [SetUp]
        public void SetUp()
        {
            _dialogs = Substitute.For<IDialogService>();
            _profileClient = Substitute.For<IPlayerProfileClient>();
            _navigation = Substitute.For<IPlayerProfileNavigation>();
            _userSession = Substitute.For<IUserSession>();
            _userSession.CurrentUser.Returns(new UserSessionData
            {
                IdUser = 7,
                AccountSessionToken = "fixture-session"
            });
            _userSession.IsAuthenticated.Returns(true);
            _commands = new PlayerProfileCommandGroup(new PlayerProfileCommandDependencyContext
            {
                DialogService = _dialogs,
                ProfileClient = _profileClient,
                ProfileNavigation = _navigation,
                UserSession = _userSession
            });
        }

        [Test]
        public async Task OpenByUsernameAsync_MissingUser_DoesNotNavigateAsync()
        {
            SetLookupResult(new PlayerProfileClientResult
            {
                FailureReason = PlayerProfileFailureReason.ProfileNotFound
            });

            await _commands.OpenByUsernameAsync("MissingPlayer");

            Assert.That(_navigation.ReceivedCalls(), Is.Empty);
        }

        [Test]
        public async Task OpenByUsernameAsync_MissingUser_ShowsNotFoundDialogAsync()
        {
            SetLookupResult(new PlayerProfileClientResult
            {
                FailureReason = PlayerProfileFailureReason.ProfileNotFound
            });

            await _commands.OpenByUsernameAsync("MissingPlayer");

            Assert.That(_dialogs.ReceivedCalls().Single().GetArguments().Single(),
                Is.EqualTo(MessageCode.FriendUserNotFound));
        }

        [Test]
        public async Task OpenByUsernameAsync_ExistingUser_OpensReturnedProfileAsync()
        {
            var profile = new PublicPlayerProfileDetails
            {
                ProfileOwnerUserId = 9,
                Username = "ExistingPlayer"
            };
            SetLookupResult(new PlayerProfileClientResult
            {
                PublicProfile = profile
            });

            await _commands.OpenByUsernameAsync("ExistingPlayer");

            Assert.That(_navigation.ReceivedCalls().Single().GetArguments().Single(), Is.SameAs(profile));
        }

        [TestCase(PlayerProfileTransportErrorKind.ConnectionFailed, "Profile_Error_ConnectionFailed")]
        [TestCase(PlayerProfileTransportErrorKind.ConnectionTimeout, "Profile_Error_ConnectionTimeout")]
        [TestCase(PlayerProfileTransportErrorKind.ClientConfigurationInvalid,
            "Profile_Error_ClientConfigurationInvalid")]
        public async Task OpenByUsernameAsync_TransportFailure_ShowsConnectionFeedbackAsync(
            PlayerProfileTransportErrorKind failureKind, string expectedKey)
        {
            SetLookupResult(new PlayerProfileClientResult
            {
                FailureReason = PlayerProfileFailureReason.ProfileUnavailable,
                TransportErrorKind = failureKind
            });

            await _commands.OpenByUsernameAsync("ExistingPlayer");

            Assert.That(_commands.FeedbackResourceKey, Is.EqualTo(expectedKey));
        }

        [Test]
        public async Task OpenByUsernameAsync_UsernameChanged_DiscardsOldResponseAsync()
        {
            var completion = new TaskCompletionSource<PlayerProfileClientResult>();
            _profileClient.GetPublicProfileAsync(Arg.Any<PublicPlayerProfileLookup>()).Returns(completion.Task);
            Task lookupTask = _commands.OpenByUsernameAsync("PreviousPlayer");
            _commands.NotifyUsernameChanged();

            completion.SetResult(new PlayerProfileClientResult
            {
                PublicProfile = new PublicPlayerProfileDetails
                {
                    ProfileOwnerUserId = 9
                }
            });
            await lookupTask;

            Assert.That(_navigation.ReceivedCalls(), Is.Empty);
        }

        [Test]
        public async Task OpenByUsernameAsync_RepeatedClick_QueriesOnceAsync()
        {
            var completion = new TaskCompletionSource<PlayerProfileClientResult>();
            _profileClient.GetPublicProfileAsync(Arg.Any<PublicPlayerProfileLookup>()).Returns(completion.Task);
            Task firstLookupTask = _commands.OpenByUsernameAsync("ExistingPlayer");

            await _commands.OpenByUsernameAsync("ExistingPlayer");
            completion.SetResult(new PlayerProfileClientResult
            {
                FailureReason = PlayerProfileFailureReason.ProfileNotFound
            });
            await firstLookupTask;

            Assert.That(_profileClient.ReceivedCalls().Count(), Is.EqualTo(1));
        }

        [Test]
        public async Task OpenByUsernameAsync_Guest_DoesNotQueryServerAsync()
        {
            _userSession.CurrentUser.Returns(new UserSessionData
            {
                IdUser = -1
            });

            await _commands.OpenByUsernameAsync("ExistingPlayer");

            Assert.That(_profileClient.ReceivedCalls(), Is.Empty);
        }

        [Test]
        public async Task SendRequestAsync_MissingUser_ShowsNotFoundDialogAsync()
        {
            SendFriendRequestViewModel model = CreateSendRequestModel();

            await model.SendRequestAsync();

            Assert.That(_dialogs.ReceivedCalls().Single().GetArguments().Single(),
                Is.EqualTo(MessageCode.FriendUserNotFound));
        }

        [Test]
        public async Task SendRequestAsync_MissingUser_DoesNotAddSentRequestAsync()
        {
            SendFriendRequestViewModel model = CreateSendRequestModel();

            await model.SendRequestAsync();

            Assert.That(model.SentRequests, Is.Empty);
        }

        [Test]
        public async Task OpenByUsernameAsync_SessionChanged_DiscardsOldResponseAsync()
        {
            var completion = new TaskCompletionSource<PlayerProfileClientResult>();
            _profileClient.GetPublicProfileAsync(Arg.Any<PublicPlayerProfileLookup>()).Returns(completion.Task);
            Task lookupTask = _commands.OpenByUsernameAsync("ExistingPlayer");
            _userSession.CurrentUser.Returns(new UserSessionData
            {
                IdUser = 8,
                AccountSessionToken = "other-session"
            });

            completion.SetResult(new PlayerProfileClientResult
            {
                PublicProfile = new PublicPlayerProfileDetails
                {
                    ProfileOwnerUserId = 9
                }
            });
            await lookupTask;

            Assert.That(_navigation.ReceivedCalls(), Is.Empty);
        }

        [Test]
        public async Task OpenByUsernameAsync_MissingUser_DoesNotKeepInlineWarningAsync()
        {
            SetLookupResult(new PlayerProfileClientResult
            {
                FailureReason = PlayerProfileFailureReason.ProfileNotFound
            });

            await _commands.OpenByUsernameAsync("MissingPlayer");

            Assert.That(_commands.FeedbackResourceKey, Is.Empty);
        }

        [Test]
        public async Task OpenByUsernameAsync_ConnectionFailure_ShowsConnectionErrorInsteadOfMissingUserAsync()
        {
            SetLookupResult(new PlayerProfileClientResult
            {
                FailureReason = PlayerProfileFailureReason.ProfileUnavailable,
                TransportErrorKind = PlayerProfileTransportErrorKind.ConnectionFailed
            });

            await _commands.OpenByUsernameAsync("ExistingPlayer");

            Assert.That(_dialogs.ReceivedCalls().Single().GetArguments().Single(),
                Is.EqualTo(MessageCode.ProfileConnectionFailed));
        }

        [Test]
        public void NotifyUsernameChanged_PreviousFailure_ClearsFeedback()
        {
            _commands.ShowUserNotFound();

            _commands.NotifyUsernameChanged();

            Assert.That(_commands.FeedbackResourceKey, Is.Empty);
        }

        private void SetLookupResult(PlayerProfileClientResult result)
        {
            _profileClient.GetPublicProfileAsync(Arg.Any<PublicPlayerProfileLookup>()).Returns(Task.FromResult(result));
        }

        private SendFriendRequestViewModel CreateSendRequestModel()
        {
            IFriendshipSession friendship = Substitute.For<IFriendshipSession>();
            IFriendsRequestClient requestClient = Substitute.For<IFriendsRequestClient>();
            friendship.RequestClient.Returns(requestClient);
            requestClient.GetSentFriendRequestByUserIdAsync(7).Returns(
                Task.FromResult<IList<FriendRequest>>(new List<FriendRequest>()));
            requestClient.SendFriendRequestAsync(7, "MissingPlayer").Returns(Task.FromResult(
                new FriendshipOperationResult
                {
                    IsSuccess = false,
                    FailureReason = FriendshipFailureReason.UserNotFound
                }));
            var services = new ViewModelUiContext(Substitute.For<INavigationService>(),
                Substitute.For<IDialogService>(), Substitute.For<ILoggerService>())
            {
                UserSession = _userSession,
                PlayerProfiles = _commands
            };
            return new SendFriendRequestViewModel(services, friendship)
            {
                Username = "MissingPlayer"
            };
        }
    }
}
