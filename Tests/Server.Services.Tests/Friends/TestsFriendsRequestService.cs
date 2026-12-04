using System;
using System.Collections.Generic;
using System.ServiceModel;
using System.Threading.Tasks;

using Application.Models.Friendship;
using Application.Ports;
using NSubstitute;
using NUnit.Framework;
using Server.Services.Tests.Support;
using Services.Contracts.Friendship;
using Services.DataContracts;
using Services.DataContracts.Friendship;
using Services.Services;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Server.Services.Tests.Friends
{
    [TestFixture]
    [NonParallelizable]
    public sealed class TestsFriendsRequestService
    {
        private const string PaddedTargetUsername = " TargetUser ";
        private const string LowerTargetUsername = "targetuser";
        private const string SenderUsername = "SenderUser";
        private const string MissingUsername = "GhostUser";
        private const string SentMessage = "Request sent";
        private const string RejectedMessage = "Request rejected";
        private const string NotFoundMessage = "User not found";

        private const int SenderId = 6001;
        private const int ReceiverId = 6002;
        private const int NotFoundErrorCode = 404;
        private const int ConflictErrorCode = 409;
        private const int ZeroCount = 0;
        private const int SingleCount = 1;
        private const byte PendingStatus = 1;

        private IFriendshipUseCase _useCase;
        private ILoggerService _logger;
        private FriendsRequestService _service;
        private FriendshipService _friendshipService;

        [SetUp]
        public void SetUp()
        {
            _useCase = Substitute.For<IFriendshipUseCase>();
            _logger = Substitute.For<ILoggerService>();
            _useCase.GetFriendsListByUserId(Arg.Any<int>()).Returns(new List<FriendSummaryData>());
            _service = new FriendsRequestService(_useCase, _logger);
            _friendshipService = new FriendshipService(_useCase, _logger);
            ClearFixtureSubscribers();
        }

        [TearDown]
        public void TearDown()
        {
            ClearFixtureSubscribers();
        }

        [Test]
        public async Task SendFriendRequestAsync_WhenSuccessful_NotifiesOnlineReceiverAsync()
        {
            IContextChannel receiverChannel = CreateOpenChannel();
            FriendRequest receivedRequest = null;
            ((IFriendshipServiceCallback)receiverChannel)
                .When(callback => callback.OnReceiveFriendRequest(Arg.Any<FriendRequest>()))
                .Do(callInfo => receivedRequest = callInfo.Arg<FriendRequest>());
            using (TestOperationContextScope.Create(receiverChannel))
            {
                _friendshipService.SubscribeSocialEvents(ReceiverId);
            }
            _useCase.SendFriendRequestAsync(SenderId, PaddedTargetUsername).Returns(Task.FromResult(
                new FriendshipActionOutcome { IsSuccess = true, Message = SentMessage }));
            _useCase.GetSentFriendRequestsByUserIdAsync(SenderId).Returns(Task.FromResult(CreateRequestDataList()));

            await _service.SendFriendRequestAsync(SenderId, PaddedTargetUsername);
            bool isReceiverMatched = receivedRequest != null &&
                receivedRequest.ReceiverUserId == ReceiverId &&
                receivedRequest.SenderUserId == SenderId;

            Assert.That(isReceiverMatched, Is.True);
        }

        [Test]
        public async Task SendFriendRequestAsync_WhenFailed_ReturnsMappedFailureOutcomeAsync()
        {
            _useCase.SendFriendRequestAsync(SenderId, MissingUsername).Returns(Task.FromResult(
                new FriendshipActionOutcome
                {
                    IsSuccess = false,
                    ErrorCode = NotFoundErrorCode,
                    Message = NotFoundMessage
                }));

            OperationResult result = await _service.SendFriendRequestAsync(SenderId, MissingUsername);
            bool isExpectedFailure = !result.IsSuccess && result.ErrorCode == NotFoundErrorCode;

            Assert.That(isExpectedFailure, Is.True);
        }

        [Test]
        public async Task AcceptFriendRequestAsync_WhenSuccessful_NotifiesSenderOfReceiverStatusAsync()
        {
            IContextChannel senderChannel = CreateOpenChannel();
            int notifiedFriendId = ZeroCount;
            ((IFriendshipServiceCallback)senderChannel)
                .When(callback => callback.OnFriendStatusChanged(Arg.Any<int>(), Arg.Any<bool>()))
                .Do(callInfo => notifiedFriendId = callInfo.ArgAt<int>(ZeroCount));
            using (TestOperationContextScope.Create(senderChannel))
            {
                _friendshipService.SubscribeSocialEvents(SenderId);
            }
            _useCase.AcceptFriendRequestAsync(ReceiverId, SenderId).Returns(Task.FromResult(
                new FriendshipActionOutcome { IsSuccess = true }));

            await _service.AcceptFriendRequestAsync(ReceiverId, SenderId);

            Assert.That(notifiedFriendId, Is.EqualTo(ReceiverId));
        }

        [Test]
        public async Task RejectFriendRequestAsync_WhenSuccessful_ReturnsMappedSuccessResultAsync()
        {
            _useCase.RejectFriendRequestAsync(ReceiverId, SenderId).Returns(Task.FromResult(
                new FriendshipActionOutcome { IsSuccess = true, Message = RejectedMessage }));

            OperationResult result = await _service.RejectFriendRequestAsync(ReceiverId, SenderId);
            bool isExpectedResultMatched = result.IsSuccess && result.Message == RejectedMessage;

            Assert.That(isExpectedResultMatched, Is.True);
        }

        [Test]
        public async Task CancelFriendRequestAsync_WhenFailed_ReturnsMappedErrorCodeAsync()
        {
            _useCase.CancelFriendRequestAsync(SenderId, ReceiverId).Returns(Task.FromResult(
                new FriendshipActionOutcome { IsSuccess = false, ErrorCode = ConflictErrorCode }));

            OperationResult result = await _service.CancelFriendRequestAsync(SenderId, ReceiverId);
            bool isErrorMatched = !result.IsSuccess && result.ErrorCode == ConflictErrorCode;

            Assert.That(isErrorMatched, Is.True);
        }

        [Test]
        public async Task GetPendingFriendRequestByUserIdAsync_PendingRequests_ReturnsMappedRequestsAsync()
        {
            _useCase.GetPendingFriendRequestsByUserIdAsync(ReceiverId)
                .Returns(Task.FromResult(CreateRequestDataList()));

            List<FriendRequest> pending = await _service.GetPendingFriendRequestByUserIdAsync(ReceiverId);
            bool isMappedCorrectly = pending.Count == SingleCount &&
                pending[ZeroCount].SenderUsername == SenderUsername &&
                pending[ZeroCount].Status == PendingStatus;

            Assert.That(isMappedCorrectly, Is.True);
        }

        [Test]
        public async Task GetSentFriendRequestByUserIdAsync_SentRequests_ReturnsMappedRequestsAsync()
        {
            _useCase.GetSentFriendRequestsByUserIdAsync(SenderId)
                .Returns(Task.FromResult(CreateRequestDataList()));

            List<FriendRequest> sent = await _service.GetSentFriendRequestByUserIdAsync(SenderId);
            bool isMappedCorrectly = sent.Count == SingleCount &&
                sent[ZeroCount].ReceiverUsername == LowerTargetUsername;

            Assert.That(isMappedCorrectly, Is.True);
        }

        private void ClearFixtureSubscribers()
        {
            _friendshipService.UnsubscribeSocialEvents(SenderId);
            _friendshipService.UnsubscribeSocialEvents(ReceiverId);
        }

        private static IContextChannel CreateOpenChannel()
        {
            IContextChannel channel = Substitute.For<IContextChannel, IFriendshipServiceCallback>();
            channel.State.Returns(CommunicationState.Opened);

            return channel;
        }

        private static List<FriendRequestData> CreateRequestDataList()
        {
            return new List<FriendRequestData>
            {
                new FriendRequestData
                {
                    SenderIdUser = SenderId,
                    SenderUsername = SenderUsername,
                    ReceiverIdUser = ReceiverId,
                    ReceiverUsername = LowerTargetUsername,
                    Status = PendingStatus,
                    RequestDate = DateTime.UtcNow
                }
            };
        }
    }
}
