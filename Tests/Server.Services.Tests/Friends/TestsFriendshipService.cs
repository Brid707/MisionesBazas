using System;
using System.Collections.Generic;
using System.Linq;
using System.ServiceModel;
using Application.Models.Friendship;
using Application.Ports;
using NSubstitute;
using NUnit.Framework;
using Services.Contracts.Friendship;
using Services.DataContracts;
using Services.DataContracts.Friendship;
using Services.Security;
using Services.Services;
using ContractData = Services.DataContracts;

namespace Server.Services.Tests.Friends
{
    [TestFixture]
    public sealed class TestsFriendshipService
    {
        private const int CallerUserId = 31;
        private const int FriendUserId = 32;
        private const int InvalidUserId = 0;
        private const string LobbyCode = "AB12C";
        private const string SenderUsername = "pilot";
        private const string OversizedLobbyCode = "ABCDEFGHIJKLMNOPQ";

        private IFriendshipUseCase _friendshipUseCase;
        private IFriendshipNotificationDispatcher _dispatcher;
        private IFriendshipRequestAuthorizer _authorizer;
        private FriendshipService _service;

        [SetUp]
        public void SetUp()
        {
            _friendshipUseCase = Substitute.For<IFriendshipUseCase>();
            _dispatcher = Substitute.For<IFriendshipNotificationDispatcher>();
            _authorizer = Substitute.For<IFriendshipRequestAuthorizer>();
            _authorizer.IsRequestAllowed(CallerUserId).Returns(true);
            _friendshipUseCase.CanSendGameInvitation(CallerUserId, FriendUserId).Returns(true);
            _service = new FriendshipService(_friendshipUseCase, _dispatcher, _authorizer);
        }

        [Test]
        public void GetFriendsListByUserId_SessionOfAnotherAccount_ThrowsFault()
        {
            Assert.That(() => _service.GetFriendsListByUserId(FriendUserId),
                Throws.TypeOf<FaultException<FriendshipOperationResult>>());
        }

        [Test]
        public void GetFriendsListByUserId_OwnSession_ReturnsPresenceOfFriends()
        {
            _friendshipUseCase.GetFriendsListByUserId(CallerUserId).Returns(new List<FriendSummaryData>
            {
                new FriendSummaryData { IdUser = FriendUserId }
            });
            _dispatcher.IsUserOnline(FriendUserId).Returns(true);

            List<Friend> friends = _service.GetFriendsListByUserId(CallerUserId);

            Assert.That(friends[0].IsOnline, Is.True);
        }

        [Test]
        public void BlockPlayer_SessionOfAnotherAccount_ReturnsSessionRequired()
        {
            FriendshipOperationResult result = _service.BlockPlayer(FriendUserId, CallerUserId);

            Assert.That(result.FailureReason,
                Is.EqualTo(ContractData.FriendshipFailureReason.AccountSessionRequired));
        }

        [Test]
        public void RemoveFriend_SessionOfAnotherAccount_DoesNotReachUseCase()
        {
            _service.RemoveFriend(FriendUserId, CallerUserId);

            _friendshipUseCase.DidNotReceiveWithAnyArgs().RemoveFriend(default, default);
        }

        [Test]
        public void UnblockPlayer_InvalidTarget_ReturnsValidationFailure()
        {
            FriendshipOperationResult result = _service.UnblockPlayer(CallerUserId, InvalidUserId);

            Assert.That(result.FailureReason,
                Is.EqualTo(ContractData.FriendshipFailureReason.ValidationFailed));
        }

        [Test]
        public void UnsubscribeSocialEvents_SessionOfAnotherAccount_KeepsSubscriber()
        {
            _service.UnsubscribeSocialEvents(FriendUserId);

            _dispatcher.DidNotReceiveWithAnyArgs().HasRemovedSubscriber(default);
        }

        [Test]
        public void SendGameInvitation_OwnSession_NotifiesReceiver()
        {
            GameInvitation invitation = CreateInvitation(CallerUserId, FriendUserId, LobbyCode);

            _service.SendGameInvitation(invitation);

            _dispatcher.Received(1).NotifyGameInvitationReceived(invitation);
        }

        [TestCase(FriendUserId, CallerUserId, LobbyCode)]
        [TestCase(CallerUserId, FriendUserId, OversizedLobbyCode)]
        [TestCase(CallerUserId, FriendUserId, null)]
        [TestCase(CallerUserId, InvalidUserId, LobbyCode)]
        public void SendGameInvitation_RejectedInvitation_DoesNotNotify(int senderUserId, int receiverUserId,
            string lobbyCode)
        {
            _service.SendGameInvitation(CreateInvitation(senderUserId, receiverUserId, lobbyCode));

            _dispatcher.DidNotReceiveWithAnyArgs().NotifyGameInvitationReceived(default);
        }

        private static GameInvitation CreateInvitation(int senderUserId, int receiverUserId, string lobbyCode)
        {
            return new GameInvitation
            {
                SenderUserId = senderUserId,
                SenderUsername = SenderUsername,
                ReceiverUserId = receiverUserId,
                LobbyCode = lobbyCode
            };
        }
        [TestCase(typeof(IFriendshipService), "GetFriendsListByUserId")]
        [TestCase(typeof(IFriendsRequestService), "GetPendingFriendRequestByUserIdAsync")]
        [TestCase(typeof(IFriendsRequestService), "GetSentFriendRequestByUserIdAsync")]
        public void QueryContract_SessionRejection_DeclaresTypedFault(Type contractType, string methodName)
        {
            FaultContractAttribute fault = contractType.GetMethod(methodName)
                .GetCustomAttributes(typeof(FaultContractAttribute), false).Cast<FaultContractAttribute>().Single();

            Assert.That(fault.DetailType, Is.EqualTo(typeof(FriendshipOperationResult)));
        }
        [Test]
        public void GetFriendsListByUserId_StorageUnavailable_ThrowsTypedFailure()
        {
            _friendshipUseCase.When(useCase => useCase.GetFriendsListByUserId(CallerUserId))
                .Throw<InvalidOperationException>();

            Assert.That(() => _service.GetFriendsListByUserId(CallerUserId),
                Throws.TypeOf<FaultException<FriendshipOperationResult>>());
        }
        [Test]
        public void UnsubscribeSocialEvents_StorageUnavailable_DoesNotBreakChannel()
        {
            _dispatcher.HasRemovedSubscriber(CallerUserId).Returns(true);
            _friendshipUseCase.When(useCase => useCase.GetFriendsListByUserId(CallerUserId))
                .Throw<InvalidOperationException>();

            Assert.That(() => _service.UnsubscribeSocialEvents(CallerUserId), Throws.Nothing);
        }

        [Test]
        public void GetFriendsListByUserId_StorageUnavailable_ReportsPersistenceFailure()
        {
            _friendshipUseCase.When(useCase => useCase.GetFriendsListByUserId(CallerUserId))
                .Throw<InvalidOperationException>();

            Assert.That(() => _service.GetFriendsListByUserId(CallerUserId),
                Throws.TypeOf<FaultException<FriendshipOperationResult>>()
                    .With.Property("Detail").Property("FailureReason")
                    .EqualTo(ContractData.FriendshipFailureReason.PersistenceFailure));
        }
    }
}
