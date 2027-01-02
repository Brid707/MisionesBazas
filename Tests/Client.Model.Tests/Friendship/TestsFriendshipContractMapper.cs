using System;
using System.Collections.Generic;
using Model.Services;
using NUnit.Framework;
using FriendContract = Model.IFriendShipService.Friend;
using FriendRequestContract = Model.IFriendShipService.FriendRequest;
using FriendshipFailureReasonContract = Model.IFriendShipService.FriendshipFailureReason;
using FriendshipOperationResultContract = Model.IFriendShipService.FriendshipOperationResult;
using GameInvitationContract = Model.IFriendShipService.GameInvitation;

namespace Client.Model.Tests.Friendship
{
    [TestFixture]
    public sealed class TestsFriendshipContractMapper
    {
        private const int SenderUserId = 7;
        private const int ReceiverUserId = 9;
        private const string SenderUsername = "captain_one";
        private const string ReceiverUsername = "pilot_two";
        private const string LobbyCode = "ABC12";
        private const byte TargetMissionCount = 10;
        private const int CurrentPlayerCount = 3;
        private const byte PlayerLimit = 5;
        private const FriendshipFailureReasonContract UnknownFailureReason =
            (FriendshipFailureReasonContract)int.MaxValue;

        private static readonly DateTime RequestedAt = new DateTime(2026, 1, 15, 0, 0, 0, DateTimeKind.Utc);

        [Test]
        public void MapFriends_MissingList_PreservesUnavailableResult()
        {
            IList<Friend> friends = FriendshipContractMapper.MapFriends(null);

            Assert.That(friends, Is.Null);
        }

        [Test]
        public void MapFriends_ListWithMissingEntry_KeepsOnlyFriendData()
        {
            var friend = new FriendContract { UserId = SenderUserId, Username = SenderUsername, IsOnline = true };

            IList<Friend> friends = FriendshipContractMapper.MapFriends(new[] { null, friend });

            Assert.That(friends, Has.One.Matches<Friend>(IsExpectedFriend));
        }

        [Test]
        public void MapFriendRequest_MissingRequest_ReturnsNull()
        {
            FriendRequest request = FriendshipContractMapper.MapFriendRequest(null);

            Assert.That(request, Is.Null);
        }

        [Test]
        public void MapFriendRequest_ReceivedRequest_PreservesData()
        {
            var contract = new FriendRequestContract
            {
                SenderUserId = SenderUserId,
                SenderUsername = SenderUsername,
                ReceiverUserId = ReceiverUserId,
                ReceiverUsername = ReceiverUsername,
                RequestedAt = RequestedAt
            };

            FriendRequest request = FriendshipContractMapper.MapFriendRequest(contract);

            Assert.That(new object[] { request.SenderUserId, request.SenderUsername, request.ReceiverUserId,
                request.ReceiverUsername, request.RequestedAt }, Is.EqualTo(new object[] { SenderUserId,
                SenderUsername, ReceiverUserId, ReceiverUsername, RequestedAt }));
        }

        [Test]
        public void MapGameInvitation_MissingInvitation_ReturnsNull()
        {
            GameInvitation invitation = FriendshipContractMapper.MapGameInvitation(null);

            Assert.That(invitation, Is.Null);
        }

        [Test]
        public void MapGameInvitation_RoundTrip_PreservesData()
        {
            var sentInvitation = new GameInvitation
            {
                SenderUserId = SenderUserId,
                SenderUsername = SenderUsername,
                ReceiverUserId = ReceiverUserId,
                LobbyCode = LobbyCode,
                TargetMissionCount = TargetMissionCount,
                CurrentPlayerCount = CurrentPlayerCount,
                PlayerLimit = PlayerLimit
            };

            GameInvitationContract contract = FriendshipContractMapper.MapToContract(sentInvitation);
            GameInvitation invitation = FriendshipContractMapper.MapGameInvitation(contract);

            Assert.That(new object[] { invitation.SenderUserId, invitation.SenderUsername, invitation.ReceiverUserId,
                invitation.LobbyCode, invitation.TargetMissionCount, invitation.CurrentPlayerCount,
                invitation.PlayerLimit }, Is.EqualTo(new object[] { SenderUserId, SenderUsername, ReceiverUserId,
                LobbyCode, TargetMissionCount, CurrentPlayerCount, PlayerLimit }));
        }

        [Test]
        public void MapOperationResult_UnavailableService_ReturnsNull()
        {
            FriendshipOperationResult result = FriendshipContractMapper.MapOperationResult(null);

            Assert.That(result, Is.Null);
        }

        [Test]
        public void MapOperationResult_AcceptedOperation_ReportsSuccess()
        {
            var contract = new FriendshipOperationResultContract { IsSuccess = true };

            FriendshipOperationResult result = FriendshipContractMapper.MapOperationResult(contract);

            Assert.That(result.IsSuccess, Is.True);
        }

        [Test]
        public void MapOperationResult_EveryContractReason_PreservesReasonName(
            [Values] FriendshipFailureReasonContract failureReason)
        {
            var contract = new FriendshipOperationResultContract { FailureReason = failureReason };

            FriendshipOperationResult result = FriendshipContractMapper.MapOperationResult(contract);

            Assert.That(result.FailureReason.ToString(), Is.EqualTo(failureReason.ToString()));
        }

        [Test]
        public void MapOperationResult_UnknownContractReason_ReportsPersistenceFailure()
        {
            var contract = new FriendshipOperationResultContract { FailureReason = UnknownFailureReason };

            FriendshipOperationResult result = FriendshipContractMapper.MapOperationResult(contract);

            Assert.That(result.FailureReason, Is.EqualTo(FriendshipFailureReason.PersistenceFailure));
        }

        private static bool IsExpectedFriend(Friend friend)
        {
            return friend.UserId == SenderUserId && friend.Username == SenderUsername && friend.IsOnline;
        }
    }
}
