using Services.Contracts.Friendship;
using Services.DataContracts.Friendship;

namespace Services.Services
{
    /// <summary>Tracks connected social subscribers and delivers their WCF callback notifications.</summary>
    public interface IFriendshipNotificationDispatcher
    {
        /// <summary>Removes the subscriber and reports whether it was connected.</summary>
        bool HasRemovedSubscriber(int userId);

        /// <summary>Removes the subscriber only while the closed channel is still its active one.</summary>
        bool HasRemovedSubscriberChannel(int userId, IFriendshipServiceCallback closedCallback);

        bool IsUserOnline(int userId);

        void NotifyAccountDeleted(int accountUserId);

        void NotifyFriendRemoved(int targetSubscriberUserId, int removedByUserId);

        void NotifyFriendRequestReceived(FriendRequest friendRequest);

        void NotifyFriendStatusChanged(FriendStatusNotification notification);

        void NotifyGameInvitationReceived(GameInvitation gameInvitation);

        void RegisterSubscriber(int userId, IFriendshipServiceCallback callback);
    }
}
