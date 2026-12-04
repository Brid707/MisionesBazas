using System;

namespace Model.Session
{
    /// <summary>Publishes server-confirmed account deletions to local observers.</summary>
    public interface IAccountDeletionNotifications
    {
        event EventHandler<AccountDeletedEventArgs> AccountDeleted;
    }
}
