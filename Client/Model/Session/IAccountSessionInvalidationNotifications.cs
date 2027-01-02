using System;

namespace Model.Session
{
    /// <summary>Publishes one local authorization invalidation for the session that owned a rejected request.</summary>
    public interface IAccountSessionInvalidationNotifications
    {
        event EventHandler<AccountSessionInvalidatedEventArgs> AccountSessionInvalidated;
    }
}
