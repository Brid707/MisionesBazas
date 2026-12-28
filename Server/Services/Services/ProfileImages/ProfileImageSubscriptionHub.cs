using System;
using System.Collections.Generic;
using System.Linq;
using System.ServiceModel;
using System.Threading;
using Application.Models;
using ProfileImages;
using Services.Contracts;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Services.Services
{
    /// <summary>Delivers profile image changes to subscribed sessions from a single background worker.</summary>
    public sealed class ProfileImageSubscriptionHub : IProfileImageSubscriptionHub
    {
        private const int MaximumSubscriptions = 128;

        private const string ProfileImageNotificationDeferredTemplate =
            "Profile image notification deferred to client reconciliation.";
        private const string ProfileImageSubscriberDisconnectedTemplate =
            "Profile image subscriber disconnected for account {AccountId}.";
        private const string ProfileImageCallbackChannelFaultedTemplate =
            "Profile image callback channel is no longer usable for account {AccountId}.";
        private const string ProfileImageSubscriberTimedOutTemplate =
            "Profile image subscriber timed out for account {AccountId}.";

        private readonly object _subscriptionLock = new object();
        private readonly Dictionary<string, Subscription> _subscriptions = new Dictionary<string, Subscription>();
        private readonly ILoggerService _logger;
        private readonly HashSet<int> _pendingOwnerIds = new HashSet<int>();
        private bool _isDeliveryRunning;

        public ProfileImageSubscriptionHub(ILoggerService logger)
        {
            _logger = logger;
        }

        public void Subscribe(int[] profileOwnerUserIds)
        {
            if (profileOwnerUserIds == null ||
                profileOwnerUserIds.Length > ProfileImageLimitPolicy.MaximumRequestedPlayers)
            {
                throw new ProfileImageException(ProfileImageFailureCodeCatalog.InvalidImageRequest);
            }
            OperationContext context = OperationContext.Current;
            string sessionId = context.SessionId;
            IProfileImageCallback callback = context.GetCallbackChannel<IProfileImageCallback>();
            lock (_subscriptionLock)
            {
                bool isNewSubscription = !_subscriptions.ContainsKey(sessionId);
                if (isNewSubscription && _subscriptions.Count >= MaximumSubscriptions)
                {
                    throw new ProfileImageException(ProfileImageFailureCodeCatalog.ImageServiceBusy);
                }
                _subscriptions[sessionId] = new Subscription(callback, profileOwnerUserIds);
                if (isNewSubscription)
                {
                    context.Channel.Closed += (_, _) => RemoveSubscription(sessionId);
                    context.Channel.Faulted += (_, _) => RemoveSubscription(sessionId);
                }
            }
        }

        public void Publish(int profileOwnerUserId)
        {
            bool shouldStartDelivery = false;
            lock (_subscriptionLock)
            {
                if (_pendingOwnerIds.Count < ProfileImageLimitPolicy.MaximumRequestedPlayers)
                {
                    _pendingOwnerIds.Add(profileOwnerUserId);
                    if (!_isDeliveryRunning)
                    {
                        _isDeliveryRunning = true;
                        shouldStartDelivery = true;
                    }
                }
                else
                {
                    _logger.Warning(ProfileImageNotificationDeferredTemplate);
                }
            }
            if (shouldStartDelivery)
            {
                ThreadPool.QueueUserWorkItem(DeliverPendingNotifications);
            }
        }

        private void DeliverPendingNotifications(object state)
        {
            int? profileOwnerUserId = DequeuePendingProfileImageOwner();
            while (profileOwnerUserId.HasValue)
            {
                NotifyAllSubscribers(profileOwnerUserId.Value);
                profileOwnerUserId = DequeuePendingProfileImageOwner();
            }
        }

        /// <summary>Returns the next pending owner, or null after marking the delivery as finished.</summary>
        private int? DequeuePendingProfileImageOwner()
        {
            int? profileOwnerUserId = null;
            lock (_subscriptionLock)
            {
                if (_pendingOwnerIds.Count > 0)
                {
                    int pendingOwnerUserId = _pendingOwnerIds.First();
                    _pendingOwnerIds.Remove(pendingOwnerUserId);
                    profileOwnerUserId = pendingOwnerUserId;
                }
                else
                {
                    _isDeliveryRunning = false;
                }
            }

            return profileOwnerUserId;
        }

        private void NotifyAllSubscribers(int profileOwnerUserId)
        {
            KeyValuePair<string, Subscription>[] subscribers;
            lock (_subscriptionLock)
            {
                subscribers = _subscriptions.Where(pair => pair.Value.OwnerIds.Contains(profileOwnerUserId)).ToArray();
            }
            foreach (KeyValuePair<string, Subscription> subscriber in subscribers)
            {
                NotifySubscriber(subscriber, profileOwnerUserId);
            }
        }

        private void NotifySubscriber(KeyValuePair<string, Subscription> subscriber, int profileOwnerUserId)
        {
            try
            {
                subscriber.Value.Callback.OnPlayerProfileImageChanged(profileOwnerUserId);
            }
            catch (CommunicationException)
            {
                RemoveSubscription(subscriber.Key);
                _logger.Warning(ProfileImageSubscriberDisconnectedTemplate, profileOwnerUserId);
            }
            catch (InvalidOperationException)
            {
                RemoveSubscription(subscriber.Key);
                _logger.Warning(ProfileImageCallbackChannelFaultedTemplate, profileOwnerUserId);
            }
            catch (TimeoutException)
            {
                RemoveSubscription(subscriber.Key);
                _logger.Warning(ProfileImageSubscriberTimedOutTemplate, profileOwnerUserId);
            }
        }

        private void RemoveSubscription(string sessionId)
        {
            lock (_subscriptionLock)
            {
                _subscriptions.Remove(sessionId);
            }
        }

        private sealed class Subscription
        {
            internal Subscription(IProfileImageCallback callback, int[] ownerIds)
            {
                Callback = callback;
                OwnerIds = new HashSet<int>(ownerIds.Where(ownerId => ownerId > 0));
            }

            internal IProfileImageCallback Callback { get; }

            internal HashSet<int> OwnerIds { get; }
        }
    }
}
