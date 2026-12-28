using Application.Ports;
using Services.Services;

namespace Host
{
    /// <summary>Connects the application deletion event to the existing social callback transport.</summary>
    internal sealed class AccountDeletionPublisher : IAccountDeletionPublisher
    {
        private readonly IFriendshipNotificationDispatcher _notificationDispatcher;

        public AccountDeletionPublisher(IFriendshipNotificationDispatcher notificationDispatcher)
        {
            _notificationDispatcher = notificationDispatcher;
        }

        public void PublishAccountDeleted(int accountUserId, int[] affectedAccountUserIds)
        {
            _notificationDispatcher.NotifyAccountDeleted(accountUserId);
        }
    }
}
