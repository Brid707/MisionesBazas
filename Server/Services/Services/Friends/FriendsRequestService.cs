using System;
using System.Collections.Generic;
using System.Linq;
using System.ServiceModel;
using System.Threading.Tasks;
using Application.Models.Friendship;
using Application.Ports;
using Domain;
using Services.Contracts.Friendship;
using Services.DataContracts;
using Services.DataContracts.Friendship;
using Services.Mapping;
using Services.Security;

namespace Services.Services
{
    /// <summary>Exposes friend request operations to the account that owns the session.</summary>
    [ServiceBehavior(InstanceContextMode = InstanceContextMode.PerCall, ConcurrencyMode = ConcurrencyMode.Multiple)]
    public sealed class FriendsRequestService : IFriendsRequestService
    {
        private readonly IFriendshipUseCase _friendshipUseCase;
        private readonly IFriendshipNotificationDispatcher _notificationDispatcher;
        private readonly IFriendshipRequestAuthorizer _requestAuthorizer;

        public FriendsRequestService(IFriendshipUseCase friendshipUseCase,
            IFriendshipNotificationDispatcher notificationDispatcher, IFriendshipRequestAuthorizer requestAuthorizer)
        {
            _friendshipUseCase = friendshipUseCase;
            _notificationDispatcher = notificationDispatcher;
            _requestAuthorizer = requestAuthorizer;
        }

        public async Task<FriendshipOperationResult> SendFriendRequestAsync(int senderUserId, string targetUsername)
        {
            FriendshipOperationResult result;
            if (!_requestAuthorizer.IsRequestAllowed(senderUserId))
            {
                result = FriendshipOperationResultMapper.CreateSessionRequiredResult();
            }
            else if (!IsTargetUsernameBounded(targetUsername))
            {
                result = FriendshipOperationResultMapper.CreateInvalidParametersResult();
            }
            else
            {
                result = FriendshipOperationResultMapper.MapToOperationResult(
                    await _friendshipUseCase.SendFriendRequestAsync(senderUserId, targetUsername));
                if (result.IsSuccess)
                {
                    await NotifyReceiverOfNewRequestAsync(senderUserId, targetUsername);
                }
            }

            return result;
        }

        public async Task<FriendshipOperationResult> AcceptFriendRequestAsync(int receiverUserId, int senderUserId)
        {
            FriendshipOperationResult result = await ExecuteAuthorizedActionAsync(receiverUserId, senderUserId,
                _friendshipUseCase.AcceptFriendRequestAsync);

            if (result.IsSuccess)
            {
                _notificationDispatcher.NotifyFriendStatusChanged(new FriendStatusNotification
                {
                    TargetSubscriberUserId = senderUserId,
                    FriendUserId = receiverUserId,
                    IsOnline = _notificationDispatcher.IsUserOnline(receiverUserId)
                });
            }

            return result;
        }

        public Task<FriendshipOperationResult> RejectFriendRequestAsync(int receiverUserId, int senderUserId)
        {
            return ExecuteAuthorizedActionAsync(receiverUserId, senderUserId,
                _friendshipUseCase.RejectFriendRequestAsync);
        }

        public Task<FriendshipOperationResult> CancelFriendRequestAsync(int senderUserId, int receiverUserId)
        {
            return ExecuteAuthorizedActionAsync(senderUserId, receiverUserId,
                _friendshipUseCase.CancelFriendRequestAsync);
        }

        public Task<List<FriendRequest>> GetPendingFriendRequestByUserIdAsync(int userId)
        {
            return QueryAuthorizedRequestsAsync(userId, _friendshipUseCase.GetPendingFriendRequestsByUserIdAsync);
        }

        public Task<List<FriendRequest>> GetSentFriendRequestByUserIdAsync(int userId)
        {
            return QueryAuthorizedRequestsAsync(userId, _friendshipUseCase.GetSentFriendRequestsByUserIdAsync);
        }

        private async Task<FriendshipOperationResult> ExecuteAuthorizedActionAsync(int requesterUserId,
            int counterpartUserId, Func<int, int, Task<FriendshipActionOutcome>> friendshipAction)
        {
            FriendshipOperationResult result;
            if (!_requestAuthorizer.IsRequestAllowed(requesterUserId))
            {
                result = FriendshipOperationResultMapper.CreateSessionRequiredResult();
            }
            else if (counterpartUserId <= 0)
            {
                result = FriendshipOperationResultMapper.CreateInvalidParametersResult();
            }
            else
            {
                result = FriendshipOperationResultMapper.MapToOperationResult(
                    await friendshipAction(requesterUserId, counterpartUserId));
            }

            return result;
        }

        private async Task<List<FriendRequest>> QueryAuthorizedRequestsAsync(int userId,
            Func<int, Task<List<FriendRequestData>>> requestQuery)
        {
            if (!_requestAuthorizer.IsRequestAllowed(userId))
            {
                throw FriendshipOperationResultMapper.CreateSessionRequiredFault();
            }

            List<FriendRequestData> domainRequests;
            try
            {
                domainRequests = await requestQuery(userId);
            }
            catch (InvalidOperationException)
            {
                // The use case already logged the storage failure.
                throw FriendshipOperationResultMapper.CreateFriendRequestsUnavailableFault();
            }

            return domainRequests.Select(MapToFriendRequest).ToList();
        }

        private async Task NotifyReceiverOfNewRequestAsync(int senderUserId, string targetUsername)
        {
            var sentRequests = new List<FriendRequestData>();
            try
            {
                sentRequests = await _friendshipUseCase.GetSentFriendRequestsByUserIdAsync(senderUserId);
            }
            catch (InvalidOperationException)
            {
                // The request is already stored and the use case logged the failed read, so only the notice is lost.
            }

            foreach (FriendRequestData requestData in sentRequests)
            {
                if (string.Equals(requestData.ReceiverUsername, targetUsername.Trim(),
                    StringComparison.OrdinalIgnoreCase))
                {
                    _notificationDispatcher.NotifyFriendRequestReceived(MapToFriendRequest(requestData));
                }
            }
        }

        private static bool IsTargetUsernameBounded(string targetUsername)
        {
            return !string.IsNullOrWhiteSpace(targetUsername) &&
                targetUsername.Trim().Length <= UserAccountRules.MaximumUsernameLength;
        }

        private static FriendRequest MapToFriendRequest(FriendRequestData requestData)
        {
            return new FriendRequest
            {
                SenderUserId = requestData.SenderIdUser,
                SenderUsername = requestData.SenderUsername,
                ReceiverUserId = requestData.ReceiverIdUser,
                ReceiverUsername = requestData.ReceiverUsername,
                Status = requestData.Status,
                RequestedAt = requestData.RequestDate
            };
        }
    }
}
