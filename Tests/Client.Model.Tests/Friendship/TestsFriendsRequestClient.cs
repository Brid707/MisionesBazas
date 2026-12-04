using System;
using System.Collections.Generic;
using System.ServiceModel;
using System.Threading.Tasks;

using Client.Model.Tests.Support;
using Model.IFriendsRequestService;
using Model.Services;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Client.Model.Tests.Friendship
{
    [TestFixture]
    public sealed class TestsFriendsRequestClient
    {
        private const string TargetUsername = "pilot_target";

        private const int SenderUserId = 401;
        private const int ReceiverUserId = 402;
        private const int ZeroCount = 0;
        private const int SingleCount = 1;
        private const int TwoFaultsCount = 2;
        private const int ThreeFaultsCount = 3;

        private IFriendsRequestService _channel;
        private ILoggerService _logger;

        [SetUp]
        public void SetUp()
        {
            _channel = Substitute.For<IFriendsRequestService, IClientChannel>();
            ((IClientChannel)_channel).State.Returns(CommunicationState.Opened);
            _logger = Substitute.For<ILoggerService>();
        }

        [Test]
        public async Task GetPendingAndSentRequestsAsync_ServerReturnsItems_MapToLists()
        {
            FriendRequest[] payload =
            {
                new FriendRequest { SenderUserId = SenderUserId, ReceiverUserId = ReceiverUserId }
            };
            _channel.GetPendingFriendRequestByUserIdAsync(ReceiverUserId).Returns(Task.FromResult(payload));
            _channel.GetSentFriendRequestByUserIdAsync(SenderUserId).Returns(Task.FromResult(payload));

            using (FriendsRequestClient client = TestWcfClientFactory.CreateFriendsRequestClient(_channel, _logger))
            {
                IList<FriendRequest> pending = await client.GetPendingFriendRequestByUserIdAsync(ReceiverUserId);
                IList<FriendRequest> sent = await client.GetSentFriendRequestByUserIdAsync(SenderUserId);
                bool mapped = pending.Count == SingleCount && sent.Count == SingleCount;

                Assert.That(mapped, Is.True);
            }
        }

        [Test]
        public async Task GetPendingAndSentRequestsAsync_TransportFaults_ReportErrorsAndReturnEmpty()
        {
            _channel.GetPendingFriendRequestByUserIdAsync(ReceiverUserId)
                .Returns(Task.FromException<FriendRequest[]>(new EndpointNotFoundException()));
            _channel.GetSentFriendRequestByUserIdAsync(SenderUserId)
                .Returns(Task.FromException<FriendRequest[]>(new TimeoutException()));
            int errorCount = ZeroCount;

            using (FriendsRequestClient client = TestWcfClientFactory.CreateFriendsRequestClient(_channel, _logger))
            {
                client.ConnectionErrorOccurred += (_, __) => errorCount++;
                IList<FriendRequest> pending = await client.GetPendingFriendRequestByUserIdAsync(ReceiverUserId);
                IList<FriendRequest> sent = await client.GetSentFriendRequestByUserIdAsync(SenderUserId);
                bool handled = pending.Count == ZeroCount && sent.Count == ZeroCount && errorCount == TwoFaultsCount;

                Assert.That(handled, Is.True);
            }
        }

        [Test]
        public async Task SendAcceptRejectAndCancelAsync_Success_ReturnOperationResults()
        {
            OperationResult ok = new OperationResult { IsSuccess = true };
            _channel.SendFriendRequestAsync(SenderUserId, TargetUsername).Returns(Task.FromResult(ok));
            _channel.AcceptFriendRequestAsync(ReceiverUserId, SenderUserId).Returns(Task.FromResult(ok));
            _channel.RejectFriendRequestAsync(ReceiverUserId, SenderUserId).Returns(Task.FromResult(ok));
            _channel.CancelFriendRequestAsync(SenderUserId, ReceiverUserId).Returns(Task.FromResult(ok));

            using (FriendsRequestClient client = TestWcfClientFactory.CreateFriendsRequestClient(_channel, _logger))
            {
                OperationResult r1 = await client.SendFriendRequestAsync(SenderUserId, TargetUsername);
                OperationResult r2 = await client.AcceptFriendRequestAsync(ReceiverUserId, SenderUserId);
                OperationResult r3 = await client.RejectFriendRequestAsync(ReceiverUserId, SenderUserId);
                OperationResult r4 = await client.CancelFriendRequestAsync(SenderUserId, ReceiverUserId);
                bool allSucceeded = r1.IsSuccess && r2.IsSuccess && r3.IsSuccess && r4.IsSuccess;

                Assert.That(allSucceeded, Is.True);
            }
        }

        [Test]
        public async Task SendAcceptAndRejectAsync_TransportFaults_ReportConnectionErrors()
        {
            _channel.SendFriendRequestAsync(SenderUserId, TargetUsername)
                .Returns(Task.FromException<OperationResult>(new EndpointNotFoundException()));
            _channel.AcceptFriendRequestAsync(ReceiverUserId, SenderUserId)
                .Returns(Task.FromException<OperationResult>(new TimeoutException()));
            _channel.RejectFriendRequestAsync(ReceiverUserId, SenderUserId)
                .Returns(Task.FromException<OperationResult>(new CommunicationException()));
            int errorCount = ZeroCount;

            using (FriendsRequestClient client = TestWcfClientFactory.CreateFriendsRequestClient(_channel, _logger))
            {
                client.ConnectionErrorOccurred += (_, __) => errorCount++;
                await client.SendFriendRequestAsync(SenderUserId, TargetUsername);
                await client.AcceptFriendRequestAsync(ReceiverUserId, SenderUserId);
                await client.RejectFriendRequestAsync(ReceiverUserId, SenderUserId);
            }

            Assert.That(errorCount, Is.EqualTo(ThreeFaultsCount));
        }

        [Test]
        public async Task CancelFriendRequestAsync_CommunicationFault_ReportsCommunicationError()
        {
            _channel.CancelFriendRequestAsync(SenderUserId, ReceiverUserId)
                .Returns(Task.FromException<OperationResult>(new CommunicationException()));
            AuthenticationErrorType? reportedError = null;

            using (FriendsRequestClient client = TestWcfClientFactory.CreateFriendsRequestClient(_channel, _logger))
            {
                client.ConnectionErrorOccurred += (_, args) => reportedError = args.ErrorType;
                await client.CancelFriendRequestAsync(SenderUserId, ReceiverUserId);
            }

            Assert.That(reportedError, Is.EqualTo(AuthenticationErrorType.CommunicationError));
        }
    }
}
