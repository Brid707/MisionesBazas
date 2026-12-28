using System;
using System.ServiceModel;
using NSubstitute;
using NUnit.Framework;
using Services.Contracts.Friendship;
using Services.DataContracts.Friendship;
using Services.Services;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Server.Services.Tests.Friends
{
    [TestFixture]
    public sealed class TestsFriendshipNotificationDispatcher
    {
        private const int SubscriberUserId = 21;
        private const int OtherUserId = 22;

        private IFriendshipServiceCallback _callback;
        private FriendshipNotificationDispatcher _dispatcher;

        [SetUp]
        public void SetUp()
        {
            _callback = Substitute.For<IFriendshipServiceCallback>();
            _dispatcher = new FriendshipNotificationDispatcher(Substitute.For<ILoggerService>());
            _dispatcher.RegisterSubscriber(SubscriberUserId, _callback);
        }

        [Test]
        public void NotifyFriendRemoved_ConnectedSubscriber_InvokesCallback()
        {
            _dispatcher.NotifyFriendRemoved(SubscriberUserId, OtherUserId);

            _callback.Received(1).OnFriendRemoved(OtherUserId);
        }

        [Test]
        public void NotifyAccountDeleted_OtherAccount_InformsConnectedSubscriber()
        {
            _dispatcher.NotifyAccountDeleted(OtherUserId);

            _callback.Received(1).OnAccountDeleted(OtherUserId);
        }

        [Test]
        public void NotifyAccountDeleted_SubscribedAccount_RemovesSubscriber()
        {
            _dispatcher.NotifyAccountDeleted(SubscriberUserId);

            Assert.That(_dispatcher.IsUserOnline(SubscriberUserId), Is.False);
        }

        [TestCase(typeof(TimeoutException))]
        [TestCase(typeof(CommunicationException))]
        public void NotifyGameInvitationReceived_CallbackFails_RemovesSubscriber(Type failureType)
        {
            _callback.When(callback => callback.OnReceiveGameInvitation(Arg.Any<GameInvitation>()))
                .Do(_ => throw (Exception)Activator.CreateInstance(failureType));

            _dispatcher.NotifyGameInvitationReceived(new GameInvitation { ReceiverUserId = SubscriberUserId });

            Assert.That(_dispatcher.IsUserOnline(SubscriberUserId), Is.False);
        }

        [Test]
        public void HasRemovedSubscriberChannel_ReplacedChannelCloses_KeepsSubscriberOnline()
        {
            _dispatcher.RegisterSubscriber(SubscriberUserId, Substitute.For<IFriendshipServiceCallback>());

            _dispatcher.HasRemovedSubscriberChannel(SubscriberUserId, _callback);

            Assert.That(_dispatcher.IsUserOnline(SubscriberUserId), Is.True);
        }
    }
}
