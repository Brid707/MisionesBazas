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
using ViewModel.Models;
using ViewModel.Services;
using ViewModel.ViewModels;

namespace Client.ViewModel.Tests
{
    [TestFixture]
    public sealed class TestsDeletedAccountViews
    {
        private const int DeletedAccountUserId = 9;
        private IFriendshipSession _session;
        private IAccountAvailability _availability;
        private IUserSession _user;
        private ViewModelUiContext _ui;

        [SetUp]
        public void SetUp()
        {
            _session = Substitute.For<IFriendshipSession, IAccountAvailability>();
            _availability = (IAccountAvailability)_session;
            _user = Substitute.For<IUserSession>();
            _user.CurrentUser.Returns(new UserSessionData
            {
                IdUser = 7,
                AccountSessionToken = "fixture-session"
            });
            _user.IsAuthenticated.Returns(true);
            _ui = new ViewModelUiContext(Substitute.For<INavigationService>(), Substitute.For<IDialogService>(),
                Substitute.For<ILoggerService>())
            {
                UserSession = _user,
                PlayerProfiles = new PlayerProfileCommandGroup(new PlayerProfileCommandDependencyContext
                {
                    UserSession = _user
                })
            };
        }

        [Test]
        public void AccountDeleted_OutgoingRequest_RemovesDeletedReceiver()
        {
            _session.RequestClient.GetSentFriendRequestByUserIdAsync(7).Returns(Task.FromResult<IList<FriendRequest>>(
                new List<FriendRequest>
                {
                    new FriendRequest
                    {
                        SenderUserId = 7,
                        ReceiverUserId = DeletedAccountUserId
                    }
                }));
            using (var model = new SendFriendRequestViewModel(_ui, _session))
            {
                MarkAccountDeleted();

                Assert.That(model.SentRequests, Is.Empty);
            }
        }

        [Test]
        public void AccountDeleted_IncomingRequest_RemovesDeletedSender()
        {
            _session.RequestClient.GetPendingFriendRequestByUserIdAsync(7).Returns(
                Task.FromResult<IList<FriendRequest>>(
                new List<FriendRequest>
                {
                    new FriendRequest
                    {
                        SenderUserId = DeletedAccountUserId,
                        ReceiverUserId = 7
                    }
                }));
            using (var model = new ManageFriendRequestViewModel(_session, _ui))
            {
                MarkAccountDeleted();

                Assert.That(model.PendingRequests, Is.Empty);
            }
        }

        [Test]
        public void AccountDeleted_OpenProfile_ClearsPersonalDetails()
        {
            using (PlayerProfileViewModel model = CreateProfile())
            {
                MarkAccountDeleted();

                Assert.That(model.ProfileDetails, Is.Null);
            }
        }

        [Test]
        public void AccountDeleted_OpenProfile_ClearsPhoto()
        {
            using (PlayerProfileViewModel model = CreateProfile())
            {
                MarkAccountDeleted();

                Assert.That(model.ProfileImage, Is.Null);
            }
        }

        [Test]
        public void ApplyPublicProfile_DeletedAccount_DiscardsLateResponse()
        {
            using (PlayerProfileViewModel model = CreateProfile())
            {
                MarkAccountDeleted();

                model.ApplyPublicProfile(CreateProfileResult());

                Assert.That(model.ProfileDetails, Is.Null);
            }
        }

        [Test]
        public async Task OpenByUserIdAsync_DeletedAccount_DoesNotOpenWindowAsync()
        {
            IPlayerProfileClient client = Substitute.For<IPlayerProfileClient>();
            client.GetPublicProfileAsync(Arg.Any<PublicPlayerProfileLookup>()).Returns(Task.FromResult(
                new PlayerProfileClientResult
                {
                    FailureReason = PlayerProfileFailureReason.ProfileNotFound
                }));
            IPlayerProfileNavigation navigation = Substitute.For<IPlayerProfileNavigation>();
            var commands = new PlayerProfileCommandGroup(new PlayerProfileCommandDependencyContext
            {
                UserSession = _user,
                ProfileClient = client,
                ProfileNavigation = navigation,
                DialogService = _ui.DialogService,
                AccountAvailability = _availability
            });

            await commands.OpenByUserIdAsync(DeletedAccountUserId);

            Assert.That(navigation.ReceivedCalls(), Is.Empty);
        }

        [Test]
        public async Task OpenByUserIdAsync_AccountDeletedDuringLookup_DiscardsResponseAsync()
        {
            var completion = new TaskCompletionSource<PlayerProfileClientResult>();
            IPlayerProfileClient client = Substitute.For<IPlayerProfileClient>();
            client.GetPublicProfileAsync(Arg.Any<PublicPlayerProfileLookup>()).Returns(completion.Task);
            IPlayerProfileNavigation navigation = Substitute.For<IPlayerProfileNavigation>();
            var commands = new PlayerProfileCommandGroup(new PlayerProfileCommandDependencyContext
            {
                UserSession = _user,
                ProfileClient = client,
                ProfileNavigation = navigation,
                DialogService = _ui.DialogService,
                AccountAvailability = _availability
            });
            Task lookup = commands.OpenByUserIdAsync(DeletedAccountUserId);
            MarkAccountDeleted();

            completion.SetResult(CreateProfileResult());
            await lookup;

            Assert.That(navigation.ReceivedCalls(), Is.Empty);
        }

        [Test]
        public void AccountDeleted_GameInvitation_RemovesDeletedSender()
        {
            using (var model = new FriendsViewModel(_ui, _session, Substitute.For<ILobbySession>()))
            {
                model.GameInvitations.Add(new GameInvitationItemViewModel(new GameInvitationDetail
                {
                    SenderUserId = DeletedAccountUserId
                }));

                MarkAccountDeleted();

                Assert.That(model.GameInvitations, Is.Empty);
            }
        }

        [Test]
        public void AccountDeleted_AcceptedFriend_RemovesDeletedPlayer()
        {
            _session.Client.GetFriendsListByUserIdAsync(7).Returns(
                Task.FromResult<IList<Model.IFriendShipService.Friend>>(new List<Model.IFriendShipService.Friend>
                {
                    new Model.IFriendShipService.Friend
                    {
                        UserId = DeletedAccountUserId,
                        Username = "FixturePlayer"
                    }
                }));
            using (var model = new FriendsViewModel(_ui, _session, Substitute.For<ILobbySession>()))
            {
                MarkAccountDeleted();

                Assert.That(model.Friends, Is.Empty);
            }
        }

        private PlayerProfileViewModel CreateProfile()
        {
            var model = new PlayerProfileViewModel(Substitute.For<IPlayerProfileClient>(),
                Substitute.For<IProfileImageCache>(), new PublicPlayerProfileLookup
                {
                    ProfileOwnerUserId = DeletedAccountUserId
                });
            model.ObserveAccountAvailability(_session, Substitute.For<ILoggerService>());
            model.ApplyPublicProfile(CreateProfileResult());
            return model;
        }

        private void MarkAccountDeleted()
        {
            _availability.IsAccountDeleted(DeletedAccountUserId).Returns(true);
            _availability.AccountDeleted += Raise.EventWith(new AccountDeletedEventArgs(DeletedAccountUserId));
        }

        private static PlayerProfileClientResult CreateProfileResult()
        {
            return new PlayerProfileClientResult
            {
                PublicProfile = new PublicPlayerProfileDetails
                {
                    ProfileOwnerUserId = DeletedAccountUserId,
                    Username = "FixturePlayer",
                    Biography = "Fixture biography"
                }
            };
        }
    }
}
