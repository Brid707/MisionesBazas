namespace Model.Session
{
    /// <summary>Provides access to the active client user session state.</summary>
    public interface IUserSession
    {
        UserSessionData CurrentUser { get; }

        bool IsAuthenticated { get; }

        void SetUser(UserSessionData user);

        void ClearSession();

        int EnsureActiveUserId();
    }
}
