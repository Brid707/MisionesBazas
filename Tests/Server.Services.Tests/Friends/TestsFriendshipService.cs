using System;
using System.Collections.Generic;
using System.ServiceModel;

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
    public sealed class TestsFriendshipService
    {
        private const string PlayerAName = "player_alpha";
        private const string PlayerBName = "player_beta";
        private const string PlayerCName = "player_gamma";
        private const string LobbyCode = "FRD01";
        private const string BlockedMessage = "Blocked";
        private const string UnblockedMessage = "Unblocked";

        private const int InvalidZeroUserId = 0;
        private const int InvalidNegativeUserId = -5;
        private const int UserIdA = 5001;
        private const int UserIdB = 5002;
        private const int UserIdC = 5003;
        private const int ZeroCount = 0;
        private const int SingleCount = 1;
        private const int TwoCount = 2;

        private IFriendshipUseCase _useCase;
        private ILoggerService _logger;
        private FriendshipService _service;

        [SetUp]
        public void SetUp()
        {
            _useCase = Substitute.For<IFriendshipUseCase>();
            _logger = Substitute.For<ILoggerService>();
            _useCase.GetFriendsListByUserId(Arg.Any<int>()).Returns(new List<FriendSummaryData>());
            _service = new FriendshipService(_useCase, _logger);
            ClearFixtureSubscribers();
        }

        [TearDown]
        public void TearDown()
        {
            ClearFixtureSubscribers();
        }

        [TestCase(InvalidZeroUserId)]
        [TestCase(InvalidNegativeUserId)]
        public void SubscribeSocialEvents_InvalidUserId_DoesNotMarkUserOnline(int invalidUserId)
        {
            _service.SubscribeSocialEvents(invalidUserId);

            Assert.That(FriendshipService.IsUserOnline(invalidUserId), Is.False);
        }

        [Test]
        public void SubscribeSocialEvents_ValidCallback_MarksUserOnline()
        {
            IContextChannel channelA = CreateOpenCallbackChannel();

            using (TestOperationContextScope.Create(channelA))
            {
                _service.SubscribeSocialEvents(UserIdA);
            }

            Assert.That(FriendshipService.IsUserOnline(UserIdA), Is.True);
        }

        [Test]
        public void SubscribeSocialEvents_OnlineFriendPresent_NotifiesFriendUserCameOnline()
        {
            IContextChannel channelA = CreateOpenCallbackChannel();
            IContextChannel channelB = CreateOpenCallbackChannel();
            bool? reportedOnline = null;
            ((IFriendshipServiceCallback)channelB)
                .When(callback => callback.OnFriendStatusChanged(UserIdA, Arg.Any<bool>()))
                .Do(callInfo => reportedOnline = callInfo.ArgAt<bool>(SingleCount));
            _useCase.GetFriendsListByUserId(UserIdA).Returns(new List<FriendSummaryData>
            {
                new FriendSummaryData { IdUser = UserIdB, Username = PlayerBName }
            });
            SubscribeUser(UserIdB, channelB);

            SubscribeUser(UserIdA, channelA);

            Assert.That(reportedOnline, Is.True);
        }

        [Test]
        public void UnsubscribeSocialEvents_OnlineUser_MarksUserOffline()
        {
            IContextChannel channelA = CreateOpenCallbackChannel();
            SubscribeUser(UserIdA, channelA);

            _service.UnsubscribeSocialEvents(UserIdA);

            Assert.That(FriendshipService.IsUserOnline(UserIdA), Is.False);
        }

        [Test]
        public void UnsubscribeSocialEvents_OnlineFriendPresent_NotifiesFriendUserWentOffline()
        {
            IContextChannel channelA = CreateOpenCallbackChannel();
            IContextChannel channelB = CreateOpenCallbackChannel();
            bool? lastOnlineState = null;
            ((IFriendshipServiceCallback)channelB)
                .When(callback => callback.OnFriendStatusChanged(UserIdA, Arg.Any<bool>()))
                .Do(callInfo => lastOnlineState = callInfo.ArgAt<bool>(SingleCount));
            _useCase.GetFriendsListByUserId(UserIdA).Returns(new List<FriendSummaryData>
            {
                new FriendSummaryData { IdUser = UserIdB, Username = PlayerBName }
            });
            SubscribeUser(UserIdB, channelB);
            SubscribeUser(UserIdA, channelA);

            _service.UnsubscribeSocialEvents(UserIdA);

            Assert.That(lastOnlineState, Is.False);
        }

        [Test]
        public void ChannelClosedEvent_ActiveSubscriber_RemovesSubscriberFromOnlineList()
        {
            IContextChannel channelA = CreateOpenCallbackChannel();
            SubscribeUser(UserIdA, channelA);

            channelA.Closed += Raise.Event();

            Assert.That(FriendshipService.IsUserOnline(UserIdA), Is.False);
        }

        [Test]
        public void HandleSubscriberChannelClosed_StaleCallback_KeepsCurrentSubscriberOnline()
        {
            IContextChannel channelA = CreateOpenCallbackChannel();
            IFriendshipServiceCallback staleCallback = Substitute.For<IFriendshipServiceCallback>();
            SubscribeUser(UserIdA, channelA);

            _service.HandleSubscriberChannelClosed(UserIdA, staleCallback);

            Assert.That(FriendshipService.IsUserOnline(UserIdA), Is.True);
        }

        [Test]
        public void GetFriendsListByUserId_MixedPresence_MapsFriendsWithOnlineFlags()
        {
            IContextChannel channelB = CreateOpenCallbackChannel();
            SubscribeUser(UserIdB, channelB);
            _useCase.GetFriendsListByUserId(UserIdA).Returns(new List<FriendSummaryData>
            {
                new FriendSummaryData { IdUser = UserIdB, Username = PlayerBName },
                new FriendSummaryData { IdUser = UserIdC, Username = PlayerCName }
            });

            List<Friend> result = _service.GetFriendsListByUserId(UserIdA);
            bool isMappedProperly = result.Count == TwoCount &&
                result[ZeroCount].UserId == UserIdB &&
                result[ZeroCount].IsOnline &&
                result[SingleCount].UserId == UserIdC &&
                !result[SingleCount].IsOnline;

            Assert.That(isMappedProperly, Is.True);
        }

        [Test]
        public void BlockPlayer_WhenSuccessful_NotifiesTargetRemoved()
        {
            IContextChannel channelB = CreateOpenCallbackChannel();
            int removedByUserId = ZeroCount;
            ((IFriendshipServiceCallback)channelB)
                .When(callback => callback.OnFriendRemoved(Arg.Any<int>()))
                .Do(callInfo => removedByUserId = callInfo.Arg<int>());
            SubscribeUser(UserIdB, channelB);
            _useCase.BlockPlayer(UserIdA, UserIdB).Returns(new FriendshipActionOutcome
            {
                IsSuccess = true,
                Message = BlockedMessage
            });

            _service.BlockPlayer(UserIdA, UserIdB);

            Assert.That(removedByUserId, Is.EqualTo(UserIdA));
        }

        [Test]
        public void UnblockPlayer_WhenSuccessful_ReturnsMappedSuccessResult()
        {
            _useCase.UnblockPlayer(UserIdA, UserIdB).Returns(new FriendshipActionOutcome
            {
                IsSuccess = true,
                Message = UnblockedMessage
            });

            OperationResult result = _service.UnblockPlayer(UserIdA, UserIdB);
            bool isExpectedOutcome = result.IsSuccess && result.Message == UnblockedMessage;

            Assert.That(isExpectedOutcome, Is.True);
        }

        [Test]
        public void RemoveFriend_WhenSuccessful_NotifiesRemovedFriend()
        {
            IContextChannel channelB = CreateOpenCallbackChannel();
            int removedByUserId = ZeroCount;
            ((IFriendshipServiceCallback)channelB)
                .When(callback => callback.OnFriendRemoved(Arg.Any<int>()))
                .Do(callInfo => removedByUserId = callInfo.Arg<int>());
            SubscribeUser(UserIdB, channelB);
            _useCase.RemoveFriend(UserIdA, UserIdB).Returns(new FriendshipActionOutcome
            {
                IsSuccess = true
            });

            _service.RemoveFriend(UserIdA, UserIdB);

            Assert.That(removedByUserId, Is.EqualTo(UserIdA));
        }

        [Test]
        public void SendGameInvitation_AllowedAndOnline_DeliversInvitationCallback()
        {
            IContextChannel channelB = CreateOpenCallbackChannel();
            GameInvitation deliveredInvitation = null;
            ((IFriendshipServiceCallback)channelB)
                .When(callback => callback.OnReceiveGameInvitation(Arg.Any<GameInvitation>()))
                .Do(callInfo => deliveredInvitation = callInfo.Arg<GameInvitation>());
            SubscribeUser(UserIdB, channelB);
            _useCase.CanSendGameInvitation(UserIdA, UserIdB).Returns(true);
            GameInvitation invitation = CreateGameInvitation();

            _service.SendGameInvitation(invitation);

            Assert.That(deliveredInvitation, Is.SameAs(invitation));
        }

        [Test]
        public void SendGameInvitation_DisallowedPair_DoesNotDeliverInvitation()
        {
            IContextChannel channelB = CreateOpenCallbackChannel();
            int deliveredCount = ZeroCount;
            ((IFriendshipServiceCallback)channelB)
                .When(callback => callback.OnReceiveGameInvitation(Arg.Any<GameInvitation>()))
                .Do(_ => deliveredCount++);
            SubscribeUser(UserIdB, channelB);
            _useCase.CanSendGameInvitation(UserIdA, UserIdB).Returns(false);

            _service.SendGameInvitation(null);
            _service.SendGameInvitation(CreateGameInvitation());

            Assert.That(deliveredCount, Is.EqualTo(ZeroCount));
        }

        [TestCase(CommunicationState.Closed)]
        [TestCase(CommunicationState.Faulted)]
        public void NotifyFriendRequestReceived_NonOpenChannel_RemovesSubscriber(CommunicationState state)
        {
            IContextChannel channelB = CreateOpenCallbackChannel();
            SubscribeUser(UserIdB, channelB);
            channelB.State.Returns(state);

            FriendshipService.NotifyFriendRequestReceived(
                new FriendRequest { ReceiverUserId = UserIdB }, _logger);

            Assert.That(FriendshipService.IsUserOnline(UserIdB), Is.False);
        }

        [Test]
        public void NotifyFriendRequestReceived_TimeoutException_RemovesSubscriber()
        {
            IContextChannel channelB = CreateOpenCallbackChannel();
            ((IFriendshipServiceCallback)channelB)
                .When(callback => callback.OnReceiveFriendRequest(Arg.Any<FriendRequest>()))
                .Do(_ => throw new TimeoutException());
            SubscribeUser(UserIdB, channelB);

            FriendshipService.NotifyFriendRequestReceived(
                new FriendRequest { ReceiverUserId = UserIdB }, _logger);

            Assert.That(FriendshipService.IsUserOnline(UserIdB), Is.False);
        }

        [Test]
        public void NotifyFriendRequestReceived_CommunicationException_RemovesSubscriber()
        {
            IContextChannel channelB = CreateOpenCallbackChannel();
            ((IFriendshipServiceCallback)channelB)
                .When(callback => callback.OnReceiveFriendRequest(Arg.Any<FriendRequest>()))
                .Do(_ => throw new CommunicationException());
            SubscribeUser(UserIdB, channelB);

            FriendshipService.NotifyFriendRequestReceived(
                new FriendRequest { ReceiverUserId = UserIdB }, _logger);

            Assert.That(FriendshipService.IsUserOnline(UserIdB), Is.False);
        }

        [Test]
        public void NotifySingleFriendStatus_ClosedChannel_RemovesSubscriber()
        {
            IContextChannel channelB = CreateOpenCallbackChannel();
            SubscribeUser(UserIdB, channelB);
            channelB.State.Returns(CommunicationState.Closed);

            FriendshipService.NotifySingleFriendStatus(CreateStatusNotification(), _logger);

            Assert.That(FriendshipService.IsUserOnline(UserIdB), Is.False);
        }

        [Test]
        public void NotifySingleFriendStatus_TimeoutException_RemovesSubscriber()
        {
            IContextChannel channelB = CreateOpenCallbackChannel();
            ((IFriendshipServiceCallback)channelB)
                .When(callback => callback.OnFriendStatusChanged(Arg.Any<int>(), Arg.Any<bool>()))
                .Do(_ => throw new TimeoutException());
            SubscribeUser(UserIdB, channelB);

            FriendshipService.NotifySingleFriendStatus(CreateStatusNotification(), _logger);

            Assert.That(FriendshipService.IsUserOnline(UserIdB), Is.False);
        }

        [Test]
        public void NotifySingleFriendStatus_CommunicationException_RemovesSubscriber()
        {
            IContextChannel channelB = CreateOpenCallbackChannel();
            ((IFriendshipServiceCallback)channelB)
                .When(callback => callback.OnFriendStatusChanged(Arg.Any<int>(), Arg.Any<bool>()))
                .Do(_ => throw new CommunicationException());
            SubscribeUser(UserIdB, channelB);

            FriendshipService.NotifySingleFriendStatus(CreateStatusNotification(), _logger);

            Assert.That(FriendshipService.IsUserOnline(UserIdB), Is.False);
        }

        [Test]
        public void NotifyFriendRemoved_ClosedChannel_RemovesSubscriber()
        {
            IContextChannel channelB = CreateOpenCallbackChannel();
            SubscribeUser(UserIdB, channelB);
            channelB.State.Returns(CommunicationState.Closed);

            _service.NotifyFriendRemoved(UserIdB, UserIdA);

            Assert.That(FriendshipService.IsUserOnline(UserIdB), Is.False);
        }

        [Test]
        public void NotifyFriendRemoved_TimeoutException_RemovesSubscriber()
        {
            IContextChannel channelB = CreateOpenCallbackChannel();
            ((IFriendshipServiceCallback)channelB)
                .When(callback => callback.OnFriendRemoved(Arg.Any<int>()))
                .Do(_ => throw new TimeoutException());
            SubscribeUser(UserIdB, channelB);

            _service.NotifyFriendRemoved(UserIdB, UserIdA);

            Assert.That(FriendshipService.IsUserOnline(UserIdB), Is.False);
        }

        [Test]
        public void NotifyFriendRemoved_CommunicationException_RemovesSubscriber()
        {
            IContextChannel channelB = CreateOpenCallbackChannel();
            ((IFriendshipServiceCallback)channelB)
                .When(callback => callback.OnFriendRemoved(Arg.Any<int>()))
                .Do(_ => throw new CommunicationException());
            SubscribeUser(UserIdB, channelB);

            _service.NotifyFriendRemoved(UserIdB, UserIdA);

            Assert.That(FriendshipService.IsUserOnline(UserIdB), Is.False);
        }

        [Test]
        public void SendGameInvitation_ClosedChannel_RemovesSubscriber()
        {
            IContextChannel channelB = CreateOpenCallbackChannel();
            SubscribeUser(UserIdB, channelB);
            channelB.State.Returns(CommunicationState.Closed);
            _useCase.CanSendGameInvitation(UserIdA, UserIdB).Returns(true);

            _service.SendGameInvitation(CreateGameInvitation());

            Assert.That(FriendshipService.IsUserOnline(UserIdB), Is.False);
        }

        [Test]
        public void SendGameInvitation_TimeoutException_RemovesSubscriber()
        {
            IContextChannel channelB = CreateOpenCallbackChannel();
            ((IFriendshipServiceCallback)channelB)
                .When(callback => callback.OnReceiveGameInvitation(Arg.Any<GameInvitation>()))
                .Do(_ => throw new TimeoutException());
            SubscribeUser(UserIdB, channelB);
            _useCase.CanSendGameInvitation(UserIdA, UserIdB).Returns(true);

            _service.SendGameInvitation(CreateGameInvitation());

            Assert.That(FriendshipService.IsUserOnline(UserIdB), Is.False);
        }

        [Test]
        public void SendGameInvitation_CommunicationException_RemovesSubscriber()
        {
            IContextChannel channelB = CreateOpenCallbackChannel();
            ((IFriendshipServiceCallback)channelB)
                .When(callback => callback.OnReceiveGameInvitation(Arg.Any<GameInvitation>()))
                .Do(_ => throw new CommunicationException());
            SubscribeUser(UserIdB, channelB);
            _useCase.CanSendGameInvitation(UserIdA, UserIdB).Returns(true);

            _service.SendGameInvitation(CreateGameInvitation());

            Assert.That(FriendshipService.IsUserOnline(UserIdB), Is.False);
        }

        private void ClearFixtureSubscribers()
        {
            _service.UnsubscribeSocialEvents(UserIdA);
            _service.UnsubscribeSocialEvents(UserIdB);
            _service.UnsubscribeSocialEvents(UserIdC);
        }

        private void SubscribeUser(int userId, IContextChannel channel)
        {
            using (TestOperationContextScope.Create(channel))
            {
                _service.SubscribeSocialEvents(userId);
            }
        }

        private static IContextChannel CreateOpenCallbackChannel()
        {
            IContextChannel channel = Substitute.For<IContextChannel, IFriendshipServiceCallback>();
            channel.State.Returns(CommunicationState.Opened);

            return channel;
        }

        private static GameInvitation CreateGameInvitation()
        {
            return new GameInvitation
            {
                SenderUserId = UserIdA,
                ReceiverUserId = UserIdB,
                LobbyCode = LobbyCode
            };
        }

        private static FriendStatusNotification CreateStatusNotification()
        {
            return new FriendStatusNotification
            {
                TargetSubscriberUserId = UserIdB,
                FriendUserId = UserIdA,
                IsOnline = true
            };
        }
    }
}
