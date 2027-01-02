namespace Model.Session
{
    /// <summary>Provides access to the active client user session state.</summary>
    public interface IUserSession : IAccountSessionInvalidationNotifications
    {
        long AccountSessionVersion { get; }

        bool IsAccountSessionInvalidated { get; }

        UserSessionData CurrentUser { get; }

        bool IsAuthenticated { get; }

        AccountSessionSnapshot CaptureAccountSession();

        bool HasInvalidatedSession(AccountSessionInvalidatedEventArgs invalidation);

        bool HasClearedInvalidatedSession(long accountSessionVersion);

        void SetUser(UserSessionData user);

        void ClearSession();

        int EnsureActiveUserId();
    }
}
