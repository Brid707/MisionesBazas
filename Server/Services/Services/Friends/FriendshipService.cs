using System;
using System.Collections.Generic;
using System.ServiceModel;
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
    /// <summary>Exposes friends, blocks, invitations and presence to the account that owns the session.</summary>
    [ServiceBehavior(ConcurrencyMode = ConcurrencyMode.Reentrant)]
    public sealed class FriendshipService : IFriendshipService
    {
        private const int MaximumInvitationLobbyCodeLength = 16;

        private readonly IFriendshipUseCase _friendshipUseCase;
        private readonly IFriendshipNotificationDispatcher _notificationDispatcher;
        private readonly IFriendshipRequestAuthorizer _requestAuthorizer;

        public FriendshipService(IFriendshipUseCase friendshipUseCase,
            IFriendshipNotificationDispatcher notificationDispatcher, IFriendshipRequestAuthorizer requestAuthorizer)
        {
            _friendshipUseCase = friendshipUseCase;
            _notificationDispatcher = notificationDispatcher;
            _requestAuthorizer = requestAuthorizer;
        }

        public void SubscribeSocialEvents(int userId)
        {
            if (_requestAuthorizer.IsRequestAllowed(userId))
            {
                OperationContext operationContext = OperationContext.Current;
                IFriendshipServiceCallback callback = operationContext != null
                    ? operationContext.GetCallbackChannel<IFriendshipServiceCallback>()
                    : null;

                if (callback != null)
                {
                    _notificationDispatcher.RegisterSubscriber(userId, callback);
                    AttachChannelDisconnectHandlers(userId, callback, operationContext.Channel);
                    NotifyFriendsAboutStatusChange(userId, true);
                }
            }
        }

        public void UnsubscribeSocialEvents(int userId)
        {
            if (_requestAuthorizer.IsRequestAllowed(userId) && _notificationDispatcher.HasRemovedSubscriber(userId))
            {
                NotifyFriendsAboutStatusChange(userId, false);
            }
        }

        public List<Friend> GetFriendsListByUserId(int userId)
        {
            if (!_requestAuthorizer.IsRequestAllowed(userId))
            {
                throw FriendshipOperationResultMapper.CreateSessionRequiredFault();
            }

            List<Friend> friends = new List<Friend>();
            List<FriendSummaryData> domainFriends;
            try
            {
                domainFriends = _friendshipUseCase.GetFriendsListByUserId(userId);
            }
            catch (InvalidOperationException)
            {
                // The use case already records the translated storage failure.
                throw FriendshipOperationResultMapper.CreatePersistenceFailureFault();
            }

            foreach (FriendSummaryData friendSummaryData in domainFriends)
            {
                friends.Add(MapToFriend(friendSummaryData));
            }

            return friends;
        }

        public FriendshipOperationResult BlockPlayer(int blockerUserId, int targetUserId)
        {
            FriendshipOperationResult result = ExecuteAuthorizedAction(blockerUserId, targetUserId,
                _friendshipUseCase.BlockPlayer);

            if (result.IsSuccess)
            {
                _notificationDispatcher.NotifyFriendRemoved(targetUserId, blockerUserId);
            }

            return result;
        }

        public FriendshipOperationResult UnblockPlayer(int blockerUserId, int targetUserId)
        {
            return ExecuteAuthorizedAction(blockerUserId, targetUserId, _friendshipUseCase.UnblockPlayer);
        }

        public FriendshipOperationResult RemoveFriend(int userId, int friendUserId)
        {
            FriendshipOperationResult result = ExecuteAuthorizedAction(userId, friendUserId,
                _friendshipUseCase.RemoveFriend);

            if (result.IsSuccess)
            {
                _notificationDispatcher.NotifyFriendRemoved(friendUserId, userId);
            }

            return result;
        }

        public void SendGameInvitation(GameInvitation gameInvitation)
        {
            bool isAllowedInvitation = IsInvitationWellFormed(gameInvitation) &&
                _requestAuthorizer.IsRequestAllowed(gameInvitation.SenderUserId) &&
                _friendshipUseCase.CanSendGameInvitation(gameInvitation.SenderUserId, gameInvitation.ReceiverUserId);

            if (isAllowedInvitation)
            {
                _notificationDispatcher.NotifyGameInvitationReceived(gameInvitation);
            }
        }

        internal void HandleSubscriberChannelClosed(int userId, IFriendshipServiceCallback closedCallback)
        {
            if (_notificationDispatcher.HasRemovedSubscriberChannel(userId, closedCallback))
            {
                NotifyFriendsAboutStatusChange(userId, false);
            }
        }

        private FriendshipOperationResult ExecuteAuthorizedAction(int requesterUserId, int targetUserId,
            Func<int, int, FriendshipActionOutcome> friendshipAction)
        {
            FriendshipOperationResult result;
            if (!_requestAuthorizer.IsRequestAllowed(requesterUserId))
            {
                result = FriendshipOperationResultMapper.CreateSessionRequiredResult();
            }
            else if (!IsValidUserId(targetUserId))
            {
                result = FriendshipOperationResultMapper.CreateInvalidParametersResult();
            }
            else
            {
                result = FriendshipOperationResultMapper.MapToOperationResult(
                    friendshipAction(requesterUserId, targetUserId));
            }

            return result;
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
            List<FriendSummaryData> friends;
            try
            {
                friends = _friendshipUseCase.GetFriendsListByUserId(userId);
            }
            catch (InvalidOperationException)
            {
                // Presence registration is complete; only its optional notice is lost and storage already logged it.
                return;
            }

            foreach (FriendSummaryData friend in friends)
            {
                _notificationDispatcher.NotifyFriendStatusChanged(new FriendStatusNotification
                {
                    TargetSubscriberUserId = friend.IdUser,
                    FriendUserId = userId,
                    IsOnline = isOnline
                });
            }
        }

        private Friend MapToFriend(FriendSummaryData friendSummaryData)
        {
            return new Friend
            {
                UserId = friendSummaryData.IdUser,
                Username = friendSummaryData.Username,
                IsOnline = _notificationDispatcher.IsUserOnline(friendSummaryData.IdUser)
            };
        }

        private static bool IsInvitationWellFormed(GameInvitation gameInvitation)
        {
            return gameInvitation != null && IsValidUserId(gameInvitation.ReceiverUserId) &&
                IsTextBounded(gameInvitation.LobbyCode, MaximumInvitationLobbyCodeLength) &&
                IsTextBounded(gameInvitation.SenderUsername, UserAccountRules.MaximumUsernameLength);
        }

        private static bool IsTextBounded(string text, int maximumLength)
        {
            return !string.IsNullOrWhiteSpace(text) && text.Length <= maximumLength;
        }

        private static bool IsValidUserId(int userId)
        {
            return userId > 0;
        }
    }
}
