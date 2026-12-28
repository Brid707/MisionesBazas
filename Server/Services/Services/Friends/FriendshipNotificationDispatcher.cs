using System;
using System.Collections.Concurrent;
using System.ServiceModel;
using Services.Contracts.Friendship;
using Services.DataContracts.Friendship;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Services.Services
{
    /// <summary>
    /// Keeps the social callback channels of the server and discards those that can no longer be reached.
    /// A single instance must be shared by every social service.
    /// </summary>
    public sealed class FriendshipNotificationDispatcher : IFriendshipNotificationDispatcher
    {
        private const string CallbackChannelClosedTemplate =
            "Callback channel closed for subscriber {UserId} during {Operation}.";
        private const string CallbackTimeoutTemplate =
            "Callback timed out for subscriber {UserId} during {Operation}.";
        private const string CallbackCommunicationFaultedTemplate =
            "Callback communication faulted for subscriber {UserId} during {Operation}.";

        private const string OperationAccountDeleted = "AccountDeleted";
        private const string OperationFriendRequest = "FriendRequest";
        private const string OperationFriendStatus = "FriendStatus";
        private const string OperationFriendRemoved = "FriendRemoved";
        private const string OperationGameInvitation = "GameInvitation";

        private readonly ConcurrentDictionary<int, IFriendshipServiceCallback> _onlineSubscribers =
            new ConcurrentDictionary<int, IFriendshipServiceCallback>();
        private readonly ILoggerService _logger;

        public FriendshipNotificationDispatcher(ILoggerService logger)
        {
            _logger = logger;
        }

        public bool HasRemovedSubscriber(int userId)
        {
            return _onlineSubscribers.TryRemove(userId, out IFriendshipServiceCallback _);
        }

        public bool HasRemovedSubscriberChannel(int userId, IFriendshipServiceCallback closedCallback)
        {
            return _onlineSubscribers.TryGetValue(userId, out IFriendshipServiceCallback activeCallback) &&
                ReferenceEquals(activeCallback, closedCallback) && HasRemovedSubscriber(userId);
        }

        public bool IsUserOnline(int userId)
        {
            return _onlineSubscribers.ContainsKey(userId);
        }

        public void NotifyAccountDeleted(int accountUserId)
        {
            HasRemovedSubscriber(accountUserId);
            foreach (int subscriberUserId in _onlineSubscribers.Keys)
            {
                DeliverCallback(subscriberUserId, OperationAccountDeleted,
                    callback => callback.OnAccountDeleted(accountUserId));
            }
        }

        public void NotifyFriendRemoved(int targetSubscriberUserId, int removedByUserId)
        {
            DeliverCallback(targetSubscriberUserId, OperationFriendRemoved,
                callback => callback.OnFriendRemoved(removedByUserId));
        }

        public void NotifyFriendRequestReceived(FriendRequest friendRequest)
        {
            if (friendRequest != null)
            {
                DeliverCallback(friendRequest.ReceiverUserId, OperationFriendRequest,
                    callback => callback.OnReceiveFriendRequest(friendRequest));
            }
        }

        public void NotifyFriendStatusChanged(FriendStatusNotification notification)
        {
            if (notification != null)
            {
                DeliverCallback(notification.TargetSubscriberUserId, OperationFriendStatus,
                    callback => callback.OnFriendStatusChanged(notification.FriendUserId, notification.IsOnline));
            }
        }

        public void NotifyGameInvitationReceived(GameInvitation gameInvitation)
        {
            if (gameInvitation != null)
            {
                DeliverCallback(gameInvitation.ReceiverUserId, OperationGameInvitation,
                    callback => callback.OnReceiveGameInvitation(gameInvitation));
            }
        }

        public void RegisterSubscriber(int userId, IFriendshipServiceCallback callback)
        {
            _onlineSubscribers[userId] = callback;
        }

        private void DeliverCallback(int subscriberUserId, string operationName,
            Action<IFriendshipServiceCallback> notificationAction)
        {
            if (_onlineSubscribers.TryGetValue(subscriberUserId, out IFriendshipServiceCallback callback))
            {
                try
                {
                    if (IsCallbackChannelOpen(callback))
                    {
                        notificationAction(callback);
                    }
                    else
                    {
                        DiscardSubscriber(subscriberUserId, operationName, CallbackChannelClosedTemplate);
                    }
                }
                catch (TimeoutException)
                {
                    DiscardSubscriber(subscriberUserId, operationName, CallbackTimeoutTemplate);
                }
                catch (CommunicationException)
                {
                    DiscardSubscriber(subscriberUserId, operationName, CallbackCommunicationFaultedTemplate);
                }
                catch (ObjectDisposedException)
                {
                    DiscardSubscriber(subscriberUserId, operationName, CallbackChannelClosedTemplate);
                }
            }
        }

        private void DiscardSubscriber(int subscriberUserId, string operationName, string warningTemplate)
        {
            HasRemovedSubscriber(subscriberUserId);
            _logger.Warning(warningTemplate, subscriberUserId, operationName);
        }

        private static bool IsCallbackChannelOpen(IFriendshipServiceCallback callback)
        {
            ICommunicationObject communicationChannel = callback as ICommunicationObject;
            return communicationChannel == null || communicationChannel.State == CommunicationState.Opened;
        }
    }
}
