using Model.GameServices;

namespace Model.Session
{
    /// <summary>
    /// Manages the authenticated client-side user session as a thread-safe singleton.
    /// </summary>
    public sealed class UserSession : IUserSession
    {
        private const int UnassignedUserId = 0;

        private static readonly object SyncRoot = new object();
        private static UserSession _instance;

        private UserSessionData _currentUser;

        private UserSession()
        {
        }

        /// <summary>
        /// Gets the singleton instance of the current user session.
        /// </summary>
        public static UserSession Current
        {
            get
            {
                if (_instance == null)
                {
                    lock (SyncRoot)
                    {
                        if (_instance == null)
                        {
                            _instance = new UserSession();
                        }
                    }
                }

                return _instance;
            }
        }

        /// <summary>
        /// Gets the data associated with the currently authenticated user.
        /// </summary>
        public UserSessionData CurrentUser => _currentUser;

        /// <summary>
        /// Gets a value indicating whether a user is currently authenticated in this session.
        /// </summary>
        public bool IsAuthenticated => _currentUser != null;

        /// <summary>
        /// Sets the active user data for this session.
        /// </summary>
        /// <param name="user">The authenticated user data to store.</param>
        public void SetUser(UserSessionData user)
        {
            _currentUser = user;
        }

        /// <summary>
        /// Keeps the guest identity issued by the server so later requests can prove it. A signed-in account and a
        /// response without a guest identity leave the session unchanged.
        /// </summary>
        /// <param name="entryDecision">The server response to a request to create or join a room.</param>
        public void PreserveGuestIdentity(LobbyResult entryDecision)
        {
            UserSessionData currentUser = _currentUser;
            bool isGuestSession = currentUser != null && currentUser.IdUser <= UnassignedUserId;
            if (isGuestSession && !string.IsNullOrEmpty(entryDecision?.GuestSessionToken))
            {
                currentUser.IdUser = entryDecision.GuestUserId;
                currentUser.GuestSessionToken = entryDecision.GuestSessionToken;
            }
        }

        /// <summary>
        /// Clears the active user data, effectively terminating the session.
        /// </summary>
        public void ClearSession()
        {
            _currentUser = null;
        }

        /// <summary>
        /// Gets the identifier of the active user, starting a guest session when no user is signed in.
        /// </summary>
        /// <returns>
        /// The identifier of the active user, or zero for a guest until the server assigns the identity.
        /// </returns>
        public int EnsureActiveUserId()
        {
            lock (SyncRoot)
            {
                if (_currentUser == null)
                {
                    _currentUser = new UserSessionData
                    {
                        IdUser = UnassignedUserId,
                        Username = string.Empty,
                        Email = string.Empty
                    };
                }

                return _currentUser.IdUser;
            }
        }
    }
}
