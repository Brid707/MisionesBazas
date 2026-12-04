using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ServiceModel;

using Application.Models.Friendship;
using Application.Ports;
using Services.Contracts.Friendship;
using Services.DataContracts;
using Services.DataContracts.Friendship;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Services.Services
{
    [ServiceBehavior(ConcurrencyMode = ConcurrencyMode.Reentrant)]
    public sealed class FriendshipService : IFriendshipService
    {
        private const string CallbackChannelClosedTemplate =
            "Callback channel closed for subscriber {UserId} during {Operation}.";
        private const string CallbackTimeoutTemplate =
            "Callback timed out for subscriber {UserId} during {Operation}.";
        private const string CallbackCommunicationFaultedTemplate =
            "Callback communication faulted for subscriber {UserId} during {Operation}.";

        private const string OperationFriendRequest = "FriendRequest";
        private const string OperationFriendStatus = "FriendStatus";
        private const string OperationFriendRemoved = "FriendRemoved";
        private const string OperationGameInvitation = "GameInvitation";

        private static readonly ConcurrentDictionary<int, IFriendshipServiceCallback> OnlineSubscribers
            = new ConcurrentDictionary<int, IFriendshipServiceCallback>();
        private readonly IFriendshipUseCase _friendshipUseCase;
        private readonly ILoggerService _logger;

        public FriendshipService(IFriendshipUseCase friendshipUseCase, ILoggerService logger)
        {
            _friendshipUseCase = friendshipUseCase;
            _logger = logger;
        }

        public static void NotifyAccountDeleted(int accountUserId, ILoggerService logger)
        {
            OnlineSubscribers.TryRemove(accountUserId, out IFriendshipServiceCallback _);
            foreach (KeyValuePair<int, IFriendshipServiceCallback> subscriber in OnlineSubscribers)
            {
                NotifyDeletionSubscriber(subscriber, accountUserId, logger);
            }
        }

        private static void NotifyDeletionSubscriber(KeyValuePair<int, IFriendshipServiceCallback> subscriber,
            int accountUserId, ILoggerService logger)
        {
            try
            {
                subscriber.Value.OnAccountDeleted(accountUserId);
            }
            catch (TimeoutException)
            {
                OnlineSubscribers.TryRemove(subscriber.Key, out IFriendshipServiceCallback _);
                logger.Warning(CallbackTimeoutTemplate, subscriber.Key, nameof(NotifyAccountDeleted));
            }
            catch (CommunicationException)
            {
                OnlineSubscribers.TryRemove(subscriber.Key, out IFriendshipServiceCallback _);
                logger.Warning(CallbackCommunicationFaultedTemplate, subscriber.Key, nameof(NotifyAccountDeleted));
            }
            catch (ObjectDisposedException)
            {
                OnlineSubscribers.TryRemove(subscriber.Key, out IFriendshipServiceCallback _);
            }
        }

        public void SubscribeSocialEvents(int userId)
        {
            if (IsValidUserId(userId))
            {
                OperationContext operationContext = OperationContext.Current;
                IFriendshipServiceCallback callback = operationContext != null
                    ? operationContext.GetCallbackChannel<IFriendshipServiceCallback>()
                    : null;

                if (callback != null)
                {
                    OnlineSubscribers[userId] = callback;
                    AttachChannelDisconnectHandlers(userId, callback, operationContext.Channel);
                    NotifyFriendsAboutStatusChange(userId, true);
                }
            }
        }

        public void UnsubscribeSocialEvents(int userId)
        {
            if (IsValidUserId(userId))
            {
                if (OnlineSubscribers.TryRemove(userId, out IFriendshipServiceCallback _))
                {
                    NotifyFriendsAboutStatusChange(userId, false);
                }
            }
        }

        public List<Friend> GetFriendsListByUserId(int userId)
        {
            List<Friend> friends = new List<Friend>();
            List<FriendSummaryData> domainFriends = _friendshipUseCase.GetFriendsListByUserId(userId);

            foreach (FriendSummaryData friendSummaryData in domainFriends)
            {
                friends.Add(MapToFriend(friendSummaryData));
            }

            return friends;
        }

        public OperationResult BlockPlayer(int blockerUserId, int targetUserId)
        {
            FriendshipActionOutcome friendshipActionOutcome = _friendshipUseCase.BlockPlayer(blockerUserId,
                targetUserId);

            if (friendshipActionOutcome.IsSuccess)
            {
                NotifyFriendRemoved(targetUserId, blockerUserId);
            }

            return MapToOperationResult(friendshipActionOutcome);
        }

        public OperationResult UnblockPlayer(int blockerUserId, int targetUserId)
        {
            FriendshipActionOutcome friendshipActionOutcome = _friendshipUseCase.UnblockPlayer(blockerUserId,
                targetUserId);

            return MapToOperationResult(friendshipActionOutcome);
        }

        public OperationResult RemoveFriend(int userId, int friendUserId)
        {
            FriendshipActionOutcome friendshipActionOutcome = _friendshipUseCase.RemoveFriend(userId, friendUserId);

            if (friendshipActionOutcome.IsSuccess)
            {
                NotifyFriendRemoved(friendUserId, userId);
            }

            return MapToOperationResult(friendshipActionOutcome);
        }

        public void SendGameInvitation(GameInvitation gameInvitation)
        {
            bool isAllowedInvitation = gameInvitation != null &&
                IsValidUserId(gameInvitation.SenderUserId) &&
                IsValidUserId(gameInvitation.ReceiverUserId) &&
                _friendshipUseCase.CanSendGameInvitation(
                    gameInvitation.SenderUserId, gameInvitation.ReceiverUserId);

            if (isAllowedInvitation &&
                OnlineSubscribers.TryGetValue(gameInvitation.ReceiverUserId,
                    out IFriendshipServiceCallback receiverCallback))
            {
                TrySendGameInvitationCallback(gameInvitation, receiverCallback);
            }
        }

        internal static bool IsUserOnline(int userId)
        {
            return OnlineSubscribers.ContainsKey(userId);
        }

        internal static void NotifyFriendRequestReceived(FriendRequest friendRequest, ILoggerService logger = null)
        {
            if (friendRequest != null && OnlineSubscribers.TryGetValue(
                friendRequest.ReceiverUserId,
                out IFriendshipServiceCallback receiverCallback))
            {
                TrySendFriendRequestCallback(friendRequest, receiverCallback, logger);
            }
        }

        internal static void NotifySingleFriendStatus(FriendStatusNotification notification,
            ILoggerService logger = null)
        {
            if (notification != null &&
                OnlineSubscribers.TryGetValue(notification.TargetSubscriberUserId,
                    out IFriendshipServiceCallback callback))
            {
                TrySendStatusChangedCallback(notification, callback, logger);
            }
        }

        internal void NotifyFriendRemoved(int targetSubscriberUserId, int removedByUserId)
        {
            if (OnlineSubscribers.TryGetValue(targetSubscriberUserId, out IFriendshipServiceCallback callback))
            {
                TrySendFriendRemovedCallback(targetSubscriberUserId, callback, removedByUserId);
            }
        }

        internal void HandleSubscriberChannelClosed(int userId, IFriendshipServiceCallback closedCallback)
        {
            if (OnlineSubscribers.TryGetValue(userId, out IFriendshipServiceCallback activeCallback) &&
                ReferenceEquals(activeCallback, closedCallback))
            {
                if (OnlineSubscribers.TryRemove(userId, out IFriendshipServiceCallback _))
                {
                    NotifyFriendsAboutStatusChange(userId, false);
                }
            }
        }

        private void AttachChannelDisconnectHandlers(int userId, IFriendshipServiceCallback callback,
            IContextChannel channel)
        {
            if (channel != null)
            {
                ChannelDisconnectObserver observer = new ChannelDisconnectObserver(this, userId, callback);
                channel.Closed += observer.OnChannelClosedOrFaulted;
                channel.Faulted += observer.OnChannelClosedOrFaulted;
            }
        }

        private void NotifyFriendsAboutStatusChange(int userId, bool isOnline)
        {
            List<FriendSummaryData> friends = _friendshipUseCase.GetFriendsListByUserId(userId);

            foreach (FriendSummaryData friend in friends)
            {
                var statusNotification = new FriendStatusNotification
                {
                    TargetSubscriberUserId = friend.IdUser,
                    FriendUserId = userId,
                    IsOnline = isOnline
                };
                NotifySingleFriendStatus(statusNotification, _logger);
            }
        }

        private static void TrySendFriendRequestCallback(FriendRequest friendRequest,
            IFriendshipServiceCallback receiverCallback, ILoggerService logger)
        {
            int subscriberUserId = friendRequest.ReceiverUserId;

            try
            {
                if (IsCallbackChannelOpen(receiverCallback))
                {
                    receiverCallback.OnReceiveFriendRequest(friendRequest);
                }
                else
                {
                    OnlineSubscribers.TryRemove(subscriberUserId, out IFriendshipServiceCallback _);
                    logger?.Warning(CallbackChannelClosedTemplate, subscriberUserId, OperationFriendRequest);
                }
            }
            catch (TimeoutException)
            {
                OnlineSubscribers.TryRemove(subscriberUserId, out IFriendshipServiceCallback _);
                logger?.Warning(CallbackTimeoutTemplate, subscriberUserId, OperationFriendRequest);
            }
            catch (CommunicationException)
            {
                OnlineSubscribers.TryRemove(subscriberUserId, out IFriendshipServiceCallback _);
                logger?.Warning(CallbackCommunicationFaultedTemplate, subscriberUserId, OperationFriendRequest);
            }
        }

        private static bool IsValidUserId(int userId)
        {
            return userId > 0;
        }

        private static void TrySendStatusChangedCallback(FriendStatusNotification notification,
            IFriendshipServiceCallback callback, ILoggerService logger)
        {
            int targetSubscriberUserId = notification.TargetSubscriberUserId;

            try
            {
                if (IsCallbackChannelOpen(callback))
                {
                    callback.OnFriendStatusChanged(notification.FriendUserId, notification.IsOnline);
                }
                else
                {
                    OnlineSubscribers.TryRemove(targetSubscriberUserId, out IFriendshipServiceCallback _);
                    logger?.Warning(CallbackChannelClosedTemplate, targetSubscriberUserId, OperationFriendStatus);
                }
            }
            catch (TimeoutException)
            {
                OnlineSubscribers.TryRemove(targetSubscriberUserId, out IFriendshipServiceCallback _);
                logger?.Warning(CallbackTimeoutTemplate, targetSubscriberUserId, OperationFriendStatus);
            }
            catch (CommunicationException)
            {
                OnlineSubscribers.TryRemove(targetSubscriberUserId, out IFriendshipServiceCallback _);
                logger?.Warning(CallbackCommunicationFaultedTemplate, targetSubscriberUserId, OperationFriendStatus);
            }
        }

        private void TrySendFriendRemovedCallback(int targetSubscriberUserId, IFriendshipServiceCallback callback,
            int removedByUserId)
        {
            try
            {
                if (IsCallbackChannelOpen(callback))
                {
                    callback.OnFriendRemoved(removedByUserId);
                }
                else
                {
                    OnlineSubscribers.TryRemove(targetSubscriberUserId, out IFriendshipServiceCallback _);
                    _logger.Warning(CallbackChannelClosedTemplate, targetSubscriberUserId, OperationFriendRemoved);
                }
            }
            catch (TimeoutException)
            {
                OnlineSubscribers.TryRemove(targetSubscriberUserId, out IFriendshipServiceCallback _);
                _logger.Warning(CallbackTimeoutTemplate, targetSubscriberUserId, OperationFriendRemoved);
            }
            catch (CommunicationException)
            {
                OnlineSubscribers.TryRemove(targetSubscriberUserId, out IFriendshipServiceCallback _);
                _logger.Warning(CallbackCommunicationFaultedTemplate, targetSubscriberUserId, OperationFriendRemoved);
            }
        }

        private void TrySendGameInvitationCallback(GameInvitation gameInvitation,
            IFriendshipServiceCallback receiverCallback)
        {
            try
            {
                if (IsCallbackChannelOpen(receiverCallback))
                {
                    receiverCallback.OnReceiveGameInvitation(gameInvitation);
                }
                else
                {
                    OnlineSubscribers.TryRemove(gameInvitation.ReceiverUserId, out IFriendshipServiceCallback _);
                    _logger.Warning(CallbackChannelClosedTemplate, gameInvitation.ReceiverUserId,
                        OperationGameInvitation);
                }
            }
            catch (TimeoutException)
            {
                OnlineSubscribers.TryRemove(gameInvitation.ReceiverUserId, out IFriendshipServiceCallback _);
                _logger.Warning(CallbackTimeoutTemplate, gameInvitation.ReceiverUserId, OperationGameInvitation);
            }
            catch (CommunicationException)
            {
                OnlineSubscribers.TryRemove(gameInvitation.ReceiverUserId, out IFriendshipServiceCallback _);
                _logger.Warning(CallbackCommunicationFaultedTemplate, gameInvitation.ReceiverUserId,
                    OperationGameInvitation);
            }
        }

        private static bool IsCallbackChannelOpen(IFriendshipServiceCallback callback)
        {
            ICommunicationObject communicationChannel = callback as ICommunicationObject;
            return communicationChannel == null || communicationChannel.State == CommunicationState.Opened;
        }

        private static Friend MapToFriend(FriendSummaryData friendSummaryData)
        {
            bool isCurrentlyConnected = IsUserOnline(friendSummaryData.IdUser);
            return new Friend
            {
                UserId = friendSummaryData.IdUser,
                Username = friendSummaryData.Username,
                IsOnline = isCurrentlyConnected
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
