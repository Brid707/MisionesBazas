using System;
using System.Collections.Generic;
using System.Linq;
using FriendContract = Model.IFriendShipService.Friend;
using FriendRequestContract = Model.IFriendShipService.FriendRequest;
using FriendshipFailureReasonContract = Model.IFriendShipService.FriendshipFailureReason;
using FriendshipOperationResultContract = Model.IFriendShipService.FriendshipOperationResult;
using GameInvitationContract = Model.IFriendShipService.GameInvitation;

namespace Model.Services
{
    /// <summary>Translates the friendship service contracts to client models and back.</summary>
    internal static class FriendshipContractMapper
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

        public static IList<Friend> MapFriends(IEnumerable<FriendContract> friends)
        {
            return (friends ?? Array.Empty<FriendContract>()).Where(friend => friend != null)
                .Select(MapFriend).ToList();
        }

        private static Friend MapFriend(FriendContract friend)
        {
            return new Friend
            {
                UserId = friend.UserId,
                Username = friend.Username,
                IsOnline = friend.IsOnline
            };
        }

        public static FriendRequest MapFriendRequest(FriendRequestContract friendRequest)
        {
            FriendRequest mappedRequest = null;
            if (friendRequest != null)
            {
                mappedRequest = new FriendRequest
                {
                    SenderUserId = friendRequest.SenderUserId,
                    SenderUsername = friendRequest.SenderUsername,
                    ReceiverUserId = friendRequest.ReceiverUserId,
                    ReceiverUsername = friendRequest.ReceiverUsername,
                    RequestedAt = friendRequest.RequestedAt
                };
            }
            return mappedRequest;
        }

        public static GameInvitation MapGameInvitation(GameInvitationContract gameInvitation)
        {
            GameInvitation mappedInvitation = null;
            if (gameInvitation != null)
            {
                mappedInvitation = new GameInvitation
                {
                    SenderUserId = gameInvitation.SenderUserId,
                    SenderUsername = gameInvitation.SenderUsername,
                    ReceiverUserId = gameInvitation.ReceiverUserId,
                    LobbyCode = gameInvitation.LobbyCode,
                    TargetMissionCount = gameInvitation.TargetMissionCount,
                    CurrentPlayerCount = gameInvitation.CurrentPlayerCount,
                    PlayerLimit = gameInvitation.PlayerLimit
                };
            }
            return mappedInvitation;
        }

        public static GameInvitationContract MapToContract(GameInvitation gameInvitation)
        {
            return new GameInvitationContract
            {
                SenderUserId = gameInvitation.SenderUserId,
                SenderUsername = gameInvitation.SenderUsername,
                ReceiverUserId = gameInvitation.ReceiverUserId,
                LobbyCode = gameInvitation.LobbyCode,
                TargetMissionCount = gameInvitation.TargetMissionCount,
                CurrentPlayerCount = gameInvitation.CurrentPlayerCount,
                PlayerLimit = gameInvitation.PlayerLimit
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
