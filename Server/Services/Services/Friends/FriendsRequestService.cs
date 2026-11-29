using System;
using System.Collections.Generic;
using System.ServiceModel;
using System.Threading.Tasks;
using Application.Models.Friendship;
using Application.Ports;
using Services.Contracts.Friendship;
using Services.DataContracts;
using Services.DataContracts.Friendship;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Services.Services
{
    [ServiceBehavior(InstanceContextMode = InstanceContextMode.PerCall, ConcurrencyMode = ConcurrencyMode.Multiple)]
    public sealed class FriendsRequestService : IFriendsRequestService
    {
        private readonly IFriendshipUseCase _friendshipUseCase;
        private readonly ILoggerService _logger;

        public FriendsRequestService(IFriendshipUseCase friendshipUseCase, ILoggerService logger)
        {
            if (friendshipUseCase == null)
            {
                throw new ArgumentNullException(nameof(friendshipUseCase));
            }

            _friendshipUseCase = friendshipUseCase;
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public async Task<OperationResult> SendFriendRequestAsync(int senderUserId, string targetUsername)
        {
            FriendshipActionOutcome friendshipActionOutcome = await
                _friendshipUseCase.SendFriendRequestAsync(senderUserId, targetUsername);

            if (friendshipActionOutcome.IsSuccess)
            {
                await NotifyReceiverOfNewRequestAsync(senderUserId, targetUsername);
            }

            return MapToOperationResult(friendshipActionOutcome);
        }

        public async Task<OperationResult> AcceptFriendRequestAsync(int receiverUserId, int senderUserId)
        {
            FriendshipActionOutcome friendshipActionOutcome = await
                _friendshipUseCase.AcceptFriendRequestAsync(receiverUserId, senderUserId);

            if (friendshipActionOutcome.IsSuccess)
            {
                bool isReceiverOnline = FriendshipService.IsUserOnline(receiverUserId);
                var statusNotification = new FriendStatusNotification
                {
                    TargetSubscriberUserId = senderUserId,
                    FriendUserId = receiverUserId,
                    IsOnline = isReceiverOnline
                };
                FriendshipService.NotifySingleFriendStatus(statusNotification, _logger);
            }

            return MapToOperationResult(friendshipActionOutcome);
        }

        public async Task<OperationResult> RejectFriendRequestAsync(int receiverUserId, int senderUserId)
        {
            FriendshipActionOutcome outcome = await 
                _friendshipUseCase.RejectFriendRequestAsync(receiverUserId, senderUserId);

            return MapToOperationResult(outcome);
        }

        public async Task<OperationResult> CancelFriendRequestAsync(int senderUserId, int receiverUserId)
        {
            FriendshipActionOutcome outcome = await 
                _friendshipUseCase.CancelFriendRequestAsync(senderUserId, receiverUserId);
            
            return MapToOperationResult(outcome);
        }

        public async Task<List<FriendRequest>> GetPendingFriendRequestByUserIdAsync(int userId)
        {
            List<FriendRequest> pendingRequests = new List<FriendRequest>();
            List<FriendRequestData> domainRequests = await 
                _friendshipUseCase.GetPendingFriendRequestsByUserIdAsync(userId);
            
            foreach (FriendRequestData friendRequestData in domainRequests)
            {
                pendingRequests.Add(MapToFriendRequest(friendRequestData));
            }

            return pendingRequests;
        }

        public async Task<List<FriendRequest>> GetSentFriendRequestByUserIdAsync(int userId)
        {
            List<FriendRequest> sentRequests = new List<FriendRequest>();
            List<FriendRequestData> domainRequests = await 
                _friendshipUseCase.GetSentFriendRequestsByUserIdAsync(userId);
            
            foreach (FriendRequestData friendRequestData in domainRequests)
            {
                sentRequests.Add(MapToFriendRequest(friendRequestData));
            }

            return sentRequests;
        }

        private async Task NotifyReceiverOfNewRequestAsync(int senderUserId, string targetUsername)
        {
            List<FriendRequestData> sentRequests = await
                _friendshipUseCase.GetSentFriendRequestsByUserIdAsync(senderUserId);

            foreach (FriendRequestData requestData in sentRequests)
            {
                if (string.Equals(requestData.ReceiverUsername, targetUsername?.Trim(), 
                    StringComparison.OrdinalIgnoreCase))
                {
                    FriendRequest friendRequest = MapToFriendRequest(requestData);
                    FriendshipService.NotifyFriendRequestReceived(friendRequest, _logger);
                }
            }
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

        private static OperationResult MapToOperationResult(FriendshipActionOutcome friendshipActionOutcome)
        {
            return new OperationResult
            {
                IsSuccess = friendshipActionOutcome.IsSuccess,
                ErrorCode = friendshipActionOutcome.ErrorCode,
                Message = friendshipActionOutcome.Message
            };
        }
    }
}
