using System;
using System.Collections.Generic;
using System.ServiceModel;
using System.Threading.Tasks;

using Client.Model.Tests.Support;
using Model.IFriendShipService;
using Model.Services;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Client.Model.Tests.Friendship
{
    [TestFixture]
    public sealed class TestsFriendshipClient
    {
        private const string FriendUsername = "friend_alpha";
        private const string LobbyCode = "FRC01";

        private const int LocalUserId = 301;
        private const int FriendUserId = 302;
        private const int ZeroCount = 0;
        private const int SingleCount = 1;
        private const int ThreeFaultsCount = 3;

        private IFriendshipService _channel;
        private ILoggerService _logger;

        [SetUp]
        public void SetUp()
        {
            _channel = Substitute.For<IFriendshipService, IClientChannel>();
            ((IClientChannel)_channel).State.Returns(CommunicationState.Opened);
            _logger = Substitute.For<ILoggerService>();
        }

        [Test]
        public async Task SubscribeSocialEventsAsync_CalledTwiceForSameUser_SubscribesOnlyOnce()
        {
            int subscribeCalls = ZeroCount;
            _channel.SubscribeSocialEventsAsync(LocalUserId).Returns(_ =>
            {
                subscribeCalls++;
                return Task.CompletedTask;
            });

            using (FriendshipClient client = TestWcfClientFactory.CreateFriendshipClient(_channel, _logger))
            {
                await client.SubscribeSocialEventsAsync(LocalUserId);
                await client.SubscribeSocialEventsAsync(LocalUserId);
            }

            Assert.That(subscribeCalls, Is.EqualTo(SingleCount));
        }

        [Test]
        public async Task SubscribeSocialEventsAsync_EndpointNotFound_RaisesConnectionFailed()
        {
            _channel.SubscribeSocialEventsAsync(LocalUserId)
                .Returns(Task.FromException(new EndpointNotFoundException()));
            AuthenticationErrorType? reportedError = null;

            using (FriendshipClient client = TestWcfClientFactory.CreateFriendshipClient(_channel, _logger))
            {
                client.ConnectionErrorOccurred += (_, args) => reportedError = args.ErrorType;
                await client.SubscribeSocialEventsAsync(LocalUserId);
            }

            Assert.That(reportedError, Is.EqualTo(AuthenticationErrorType.ConnectionFailed));
        }

        [Test]
        public async Task UnsubscribeSocialEventsAsync_Success_ResetsSubscriptionAndInvokesChannel()
        {
            int unsubscribeCalls = ZeroCount;
            _channel.UnsubscribeSocialEventsAsync(LocalUserId).Returns(_ =>
            {
                unsubscribeCalls++;
                return Task.CompletedTask;
            });

            using (FriendshipClient client = TestWcfClientFactory.CreateFriendshipClient(_channel, _logger))
            {
                await client.UnsubscribeSocialEventsAsync(LocalUserId);
            }

            Assert.That(unsubscribeCalls, Is.EqualTo(SingleCount));
        }

        [Test]
        public async Task GetFriendsListByUserIdAsync_ServerReturnsFriends_MapsToList()
        {
            _channel.GetFriendsListByUserIdAsync(LocalUserId).Returns(Task.FromResult(new[]
            {
                new Friend { UserId = FriendUserId, Username = FriendUsername, IsOnline = true }
            }));

            using (FriendshipClient client = TestWcfClientFactory.CreateFriendshipClient(_channel, _logger))
            {
                IList<Friend> result = await client.GetFriendsListByUserIdAsync(LocalUserId);
                bool mapped = result.Count == SingleCount && result[ZeroCount].UserId == FriendUserId;

                Assert.That(mapped, Is.True);
            }
        }

        [Test]
        public async Task GetFriendsListByUserIdAsync_Timeout_ReturnsEmptyListAndReportsTimeout()
        {
            _channel.GetFriendsListByUserIdAsync(LocalUserId)
                .Returns(Task.FromException<Friend[]>(new TimeoutException()));
            AuthenticationErrorType? reportedError = null;

            using (FriendshipClient client = TestWcfClientFactory.CreateFriendshipClient(_channel, _logger))
            {
                client.ConnectionErrorOccurred += (_, args) => reportedError = args.ErrorType;
                IList<Friend> result = await client.GetFriendsListByUserIdAsync(LocalUserId);
                bool handled = result.Count == ZeroCount && reportedError == AuthenticationErrorType.Timeout;

                Assert.That(handled, Is.True);
            }
        }

        [Test]
        public async Task RemoveBlockUnblockAndInviteAsync_Success_ReturnExpectedOutcomes()
        {
            _channel.RemoveFriendAsync(LocalUserId, FriendUserId)
                .Returns(Task.FromResult(new OperationResult { IsSuccess = true }));
            _channel.BlockPlayerAsync(LocalUserId, FriendUserId)
                .Returns(Task.FromResult(new OperationResult { IsSuccess = true }));
            _channel.UnblockPlayerAsync(LocalUserId, FriendUserId)
                .Returns(Task.FromResult(new OperationResult { IsSuccess = true }));
            _channel.SendGameInvitationAsync(Arg.Any<GameInvitation>()).Returns(Task.CompletedTask);

            using (FriendshipClient client = TestWcfClientFactory.CreateFriendshipClient(_channel, _logger))
            {
                OperationResult r1 = await client.RemoveFriendAsync(LocalUserId, FriendUserId);
                OperationResult r2 = await client.BlockPlayerAsync(LocalUserId, FriendUserId);
                OperationResult r3 = await client.UnblockPlayerAsync(LocalUserId, FriendUserId);
                await client.SendGameInvitationAsync(new GameInvitation
                {
                    SenderUserId = LocalUserId,
                    ReceiverUserId = FriendUserId,
                    LobbyCode = LobbyCode
                });
                bool allSucceeded = r1.IsSuccess && r2.IsSuccess && r3.IsSuccess;

                Assert.That(allSucceeded, Is.True);
            }
        }

        [Test]
        public async Task RemoveBlockAndUnblockAsync_TransportFaults_ReportConnectionErrors()
        {
            _channel.RemoveFriendAsync(LocalUserId, FriendUserId)
                .Returns(Task.FromException<OperationResult>(new EndpointNotFoundException()));
            _channel.BlockPlayerAsync(LocalUserId, FriendUserId)
                .Returns(Task.FromException<OperationResult>(new TimeoutException()));
            _channel.UnblockPlayerAsync(LocalUserId, FriendUserId)
                .Returns(Task.FromException<OperationResult>(new CommunicationException()));
            int errorCount = ZeroCount;

            using (FriendshipClient client = TestWcfClientFactory.CreateFriendshipClient(_channel, _logger))
            {
                client.ConnectionErrorOccurred += (_, __) => errorCount++;
                await client.RemoveFriendAsync(LocalUserId, FriendUserId);
                await client.BlockPlayerAsync(LocalUserId, FriendUserId);
                await client.UnblockPlayerAsync(LocalUserId, FriendUserId);
            }

            Assert.That(errorCount, Is.EqualTo(ThreeFaultsCount));
        }

        [Test]
        public async Task SendGameInvitationAsync_CommunicationException_ReportsCommunicationError()
        {
            _channel.SendGameInvitationAsync(Arg.Any<GameInvitation>())
                .Returns(Task.FromException(new CommunicationException()));
            AuthenticationErrorType? reportedError = null;

            using (FriendshipClient client = TestWcfClientFactory.CreateFriendshipClient(_channel, _logger))
            {
                client.ConnectionErrorOccurred += (_, args) => reportedError = args.ErrorType;
                await client.SendGameInvitationAsync(new GameInvitation { LobbyCode = LobbyCode });
            }

            Assert.That(reportedError, Is.EqualTo(AuthenticationErrorType.CommunicationError));
        }

        [Test]
        public void CallbackNotifications_AllSocialEvents_RaiseCorrespondingClientEvents()
        {
            FriendRequest receivedRequest = null;
            int statusUserId = ZeroCount;
            int deletedUserId = ZeroCount;
            int removedUserId = ZeroCount;
            GameInvitation receivedInvitation = null;

            using (FriendshipClient client = TestWcfClientFactory.CreateFriendshipClient(_channel, _logger))
            {
                client.FriendRequestReceived += (_, args) => receivedRequest = args.FriendRequest;
                client.FriendStatusChanged += (_, args) => statusUserId = args.FriendUserId;
                client.AccountDeleted += (_, args) => deletedUserId = args.AccountUserId;
                client.FriendRemoved += (_, args) => removedUserId = args.RemovedByUserId;
                client.GameInvitationReceived += (_, args) => receivedInvitation = args.Invitation;

                client.OnReceiveFriendRequest(new FriendRequest { SenderUserId = FriendUserId });
                client.OnFriendStatusChanged(FriendUserId, true);
                client.OnAccountDeleted(FriendUserId);
                client.OnFriendRemoved(FriendUserId);
                client.OnReceiveGameInvitation(new GameInvitation { LobbyCode = LobbyCode });

                bool allRaised = receivedRequest?.SenderUserId == FriendUserId &&
                    statusUserId == FriendUserId &&
                    deletedUserId == FriendUserId &&
                    removedUserId == FriendUserId &&
                    receivedInvitation?.LobbyCode == LobbyCode;

                Assert.That(allRaised, Is.True);
            }
        }
    }
}
