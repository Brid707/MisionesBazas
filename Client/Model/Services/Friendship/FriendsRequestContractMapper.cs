using System;
using System.Collections.Generic;
using System.Linq;
using FriendRequestContract = Model.IFriendsRequestService.FriendRequest;
using FriendshipFailureReasonContract = Model.IFriendsRequestService.FriendshipFailureReason;
using FriendshipOperationResultContract = Model.IFriendsRequestService.FriendshipOperationResult;

namespace Model.Services
{
    /// <summary>Translates the friend request service contracts to client models.</summary>
    internal static class FriendsRequestContractMapper
    {
        private static readonly IReadOnlyDictionary<FriendshipFailureReasonContract, FriendshipFailureReason>
            FailureReasonsByContract = new Dictionary<FriendshipFailureReasonContract, FriendshipFailureReason>
            {
                { FriendshipFailureReasonContract.None, FriendshipFailureReason.None },
                { FriendshipFailureReasonContract.ValidationFailed, FriendshipFailureReason.ValidationFailed },
                { FriendshipFailureReasonContract.UserNotFound, FriendshipFailureReason.UserNotFound },
                { FriendshipFailureReasonContract.Duplicate, FriendshipFailureReason.Duplicate },
                { FriendshipFailureReasonContract.PlayerBlocked, FriendshipFailureReason.PlayerBlocked },
                { FriendshipFailureReasonContract.InvalidState, FriendshipFailureReason.InvalidState },
                { FriendshipFailureReasonContract.PersistenceFailure, FriendshipFailureReason.PersistenceFailure },
                {
                    FriendshipFailureReasonContract.AccountSessionRequired,
                    FriendshipFailureReason.AccountSessionRequired
                }
            };

        public static IList<FriendRequest> MapFriendRequests(IEnumerable<FriendRequestContract> friendRequests)
        {
            return (friendRequests ?? Array.Empty<FriendRequestContract>()).Where(request => request != null)
                .Select(MapFriendRequest).ToList();
        }

        private static FriendRequest MapFriendRequest(FriendRequestContract friendRequest)
        {
            return new FriendRequest
            {
                SenderUserId = friendRequest.SenderUserId,
                SenderUsername = friendRequest.SenderUsername,
                ReceiverUserId = friendRequest.ReceiverUserId,
                ReceiverUsername = friendRequest.ReceiverUsername,
                RequestedAt = friendRequest.RequestedAt
            };
        }

        public static FriendshipOperationResult MapOperationResult(FriendshipOperationResultContract operationResult)
        {
            FriendshipOperationResult result = null;
            if (operationResult != null)
            {
                result = new FriendshipOperationResult
                {
                    IsSuccess = operationResult.IsSuccess,
                    FailureReason = MapFailureReason(operationResult.FailureReason)
                };
            }
            return result;
        }

        private static FriendshipFailureReason MapFailureReason(FriendshipFailureReasonContract failureReason)
        {
            return FailureReasonsByContract.TryGetValue(failureReason, out FriendshipFailureReason mappedReason)
                ? mappedReason
                : FriendshipFailureReason.PersistenceFailure;
        }
    }
}
