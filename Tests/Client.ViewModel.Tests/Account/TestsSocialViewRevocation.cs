using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Model.Services;
using Model.Session;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions.Ports;
using ViewModel.Services;
using ViewModel.ViewModels;

namespace Client.ViewModel.Tests
{
    [TestFixture]
    [NonParallelizable]
    public sealed class TestsSocialViewRevocation
    {
        private const int AccountUserId = 101;
        private const int FriendUserId = 202;
        private IFriendshipSession _friendship;
        private IFriendshipClient _socialClient;
        private IFriendsRequestClient _requests;
        private ViewModelUiContext _services;
        private SynchronizationContext _previousContext;

        [SetUp]
        public void SetUp()
        {
            _previousContext = SynchronizationContext.Current;
            SynchronizationContext.SetSynchronizationContext(null);
            UserSession.Current.SetUser(new UserSessionData
            {
                IdUser = AccountUserId,
                AccountSessionToken = "fixture-view-session"
            });
            _socialClient = Substitute.For<IFriendshipClient>();
            _socialClient.SubscribeSocialEventsAsync(AccountUserId).Returns(Task.CompletedTask);
            _socialClient.GetFriendsListByUserIdAsync(AccountUserId).Returns(new List<Friend>());
            _requests = Substitute.For<IFriendsRequestClient>();
            _friendship = Substitute.For<IFriendshipSession>();
            _friendship.Client.Returns(_socialClient);
            _friendship.RequestClient.Returns(_requests);
            _services = new ViewModelUiContext(Substitute.For<INavigationService>(),
                Substitute.For<IDialogService>(), Substitute.For<ILoggerService>())
            {
                UserSession = UserSession.Current
            };
        }

        [TearDown]
        public void TearDown()
        {
            UserSession.Current.ClearSession();
            SynchronizationContext.SetSynchronizationContext(_previousContext);
        }

        [Test]
        public void LoadFriendsListAsync_LateReplyAfterRevocation_DoesNotRepopulate()
        {
            var pending = new TaskCompletionSource<IList<Friend>>();
            _socialClient.GetFriendsListByUserIdAsync(AccountUserId).Returns(pending.Task);
            using (var viewModel = new FriendsViewModel(_services, _friendship, Substitute.For<ILobbySession>()))
            {
                InvalidateSession();

                pending.SetResult(new[]
                {
                    new Friend
                    {
                        UserId = FriendUserId,
                        Username = "stale-friend"
                    }
                });

                Assert.That(viewModel.Friends, Is.Empty);
            }
        }

        [Test]
        public void LoadPendingRequestsAsync_LateReplyAfterRevocation_DoesNotRepopulate()
        {
            var pending = new TaskCompletionSource<IList<FriendRequest>>();
            _requests.GetPendingFriendRequestByUserIdAsync(AccountUserId).Returns(pending.Task);
            using (var viewModel = new ManageFriendRequestViewModel(_friendship, _services))
            {
                InvalidateSession();

                pending.SetResult(new[]
                {
                    new FriendRequest
                    {
                        SenderUserId = FriendUserId
                    }
                });

                Assert.That(viewModel.PendingRequests, Is.Empty);
            }
        }

        [Test]
        public void LoadSentRequestsAsync_LateReplyAfterRevocation_DoesNotRepopulate()
        {
            var pending = new TaskCompletionSource<IList<FriendRequest>>();
            _requests.GetSentFriendRequestByUserIdAsync(AccountUserId).Returns(pending.Task);
            using (var viewModel = new SendFriendRequestViewModel(_services, _friendship))
            {
                InvalidateSession();

                pending.SetResult(new[]
                {
                    new FriendRequest
                    {
                        ReceiverUserId = FriendUserId
                    }
                });

                Assert.That(viewModel.SentRequests, Is.Empty);
            }
        }

        [Test]
        public void LoadFriendsListAsync_NotificationAfterRevocation_DoesNotQuery()
        {
            using (var viewModel = new FriendsViewModel(_services, _friendship, Substitute.For<ILobbySession>()))
            {
                InvalidateSession();

                _friendship.FriendsListChanged += Raise.Event();

                Assert.That(_socialClient.ReceivedCalls().Count(call => call.GetMethodInfo().Name ==
                    nameof(IFriendshipClient.GetFriendsListByUserIdAsync)), Is.EqualTo(1));
            }
        }

        [Test]
        public async Task SendRequestAsync_RevokedSession_DoesNotDisplayAnotherErrorAsync()
        {
            using (var viewModel = new SendFriendRequestViewModel(_services, _friendship))
            {
                viewModel.Username = "fixture-friend";
                _services.DialogService.ClearReceivedCalls();
                InvalidateSession();

                await viewModel.SendRequestAsync();

                Assert.That(_services.DialogService.ReceivedCalls(), Is.Empty);
            }
        }

        private static void InvalidateSession()
        {
            UserSession.Current.HasInvalidatedSession(new AccountSessionInvalidatedEventArgs(AccountUserId,
                UserSession.Current.AccountSessionVersion));
        }
    }
}
