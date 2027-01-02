using System;
using System.Collections.Generic;
using Model.Services;
using NUnit.Framework;
using FriendRequestContract = Model.IFriendsRequestService.FriendRequest;
using FriendshipFailureReasonContract = Model.IFriendsRequestService.FriendshipFailureReason;
using FriendshipOperationResultContract = Model.IFriendsRequestService.FriendshipOperationResult;

namespace Client.Model.Tests.Friendship
{
    [TestFixture]
    public sealed class TestsFriendsRequestContractMapper
    {
        private const int SenderUserId = 7;
        private const int ReceiverUserId = 9;
        private const string SenderUsername = "captain_one";
        private const string ReceiverUsername = "pilot_two";
        private const FriendshipFailureReasonContract UnknownFailureReason =
            (FriendshipFailureReasonContract)int.MaxValue;

        private static readonly DateTime RequestedAt = new DateTime(2026, 1, 15, 0, 0, 0, DateTimeKind.Utc);

        [Test]
        public void MapFriendRequests_MissingList_PreservesUnavailableResult()
        {
            IList<FriendRequest> requests = FriendsRequestContractMapper.MapFriendRequests(null);

            Assert.That(requests, Is.Null);
        }

        [Test]
        public void MapFriendRequests_ListWithMissingEntry_KeepsOnlyRequestData()
        {
            var contract = new FriendRequestContract
            {
                SenderUserId = SenderUserId,
                SenderUsername = SenderUsername,
                ReceiverUserId = ReceiverUserId,
                ReceiverUsername = ReceiverUsername,
                RequestedAt = RequestedAt
            };

            IList<FriendRequest> requests = FriendsRequestContractMapper.MapFriendRequests(new[] { null, contract });

            Assert.That(requests, Has.One.Matches<FriendRequest>(IsExpectedRequest));
        }

        [Test]
        public void MapOperationResult_UnavailableService_ReturnsNull()
        {
            FriendshipOperationResult result = FriendsRequestContractMapper.MapOperationResult(null);

            Assert.That(result, Is.Null);
        }

        [Test]
        public void MapOperationResult_AcceptedOperation_ReportsSuccess()
        {
            var contract = new FriendshipOperationResultContract { IsSuccess = true };

            FriendshipOperationResult result = FriendsRequestContractMapper.MapOperationResult(contract);

            Assert.That(result.IsSuccess, Is.True);
        }

        [Test]
        public void MapOperationResult_EveryContractReason_PreservesReasonName(
            [Values] FriendshipFailureReasonContract failureReason)
        {
            var contract = new FriendshipOperationResultContract { FailureReason = failureReason };

            FriendshipOperationResult result = FriendsRequestContractMapper.MapOperationResult(contract);

            Assert.That(result.FailureReason.ToString(), Is.EqualTo(failureReason.ToString()));
        }

        [Test]
        public void MapOperationResult_UnknownContractReason_ReportsPersistenceFailure()
        {
            var contract = new FriendshipOperationResultContract { FailureReason = UnknownFailureReason };

            FriendshipOperationResult result = FriendsRequestContractMapper.MapOperationResult(contract);

            Assert.That(result.FailureReason, Is.EqualTo(FriendshipFailureReason.PersistenceFailure));
        }

        private static bool IsExpectedRequest(FriendRequest request)
        {
            return request.SenderUserId == SenderUserId && request.SenderUsername == SenderUsername &&
                request.ReceiverUserId == ReceiverUserId && request.ReceiverUsername == ReceiverUsername &&
                request.RequestedAt == RequestedAt;
        }
    }
}
