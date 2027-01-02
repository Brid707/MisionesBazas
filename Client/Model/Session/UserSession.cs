using System;

using Model.Services;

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
        private long _accountSessionVersion;
        private bool _isAccountSessionInvalidated;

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
        public UserSessionData CurrentUser
        {
            get
            {
                lock (SyncRoot)
                {
                    return _currentUser;
                }
            }
        }

        public long AccountSessionVersion
        {
            get
            {
                lock (SyncRoot)
                {
                    return _accountSessionVersion;
                }
            }
        }

        public bool IsAccountSessionInvalidated
        {
            get
            {
                lock (SyncRoot)
                {
                    return _isAccountSessionInvalidated;
                }
            }
        }

        /// <summary>
        /// Gets a value indicating whether a user is currently authenticated in this session.
        /// </summary>
        public bool IsAuthenticated => CurrentUser != null && !IsAccountSessionInvalidated;

        public event EventHandler<AccountSessionInvalidatedEventArgs> AccountSessionInvalidated;

        /// <summary>
        /// Sets the active user data for this session.
        /// </summary>
        /// <param name="user">The authenticated user data to store.</param>
        public void SetUser(UserSessionData user)
        {
            lock (SyncRoot)
            {
                _currentUser = user;
                _accountSessionVersion++;
                _isAccountSessionInvalidated = false;
            }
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
            lock (SyncRoot)
            {
                _currentUser = null;
                _accountSessionVersion++;
                _isAccountSessionInvalidated = false;
            }
        }

        public AccountSessionSnapshot CaptureAccountSession()
        {
            lock (SyncRoot)
            {
                return new AccountSessionSnapshot(_currentUser?.IdUser ?? UnassignedUserId,
                    _accountSessionVersion, _currentUser?.AccountSessionToken);
            }
        }

        public bool HasInvalidatedSession(AccountSessionInvalidatedEventArgs invalidation)
        {
            bool hasInvalidated = false;
            lock (SyncRoot)
            {
                if (!_isAccountSessionInvalidated && invalidation.AccountSessionVersion == _accountSessionVersion &&
                    invalidation.AccountUserId > UnassignedUserId && _currentUser?.IdUser == invalidation.AccountUserId)
                {
                    _isAccountSessionInvalidated = true;
                    hasInvalidated = true;
                }
            }
            if (hasInvalidated)
            {
                AccountSessionInvalidated?.Invoke(this, invalidation);
            }
            return hasInvalidated;
        }

        public bool HasClearedInvalidatedSession(long accountSessionVersion)
        {
            bool hasCleared = false;
            lock (SyncRoot)
            {
                if (_isAccountSessionInvalidated && _accountSessionVersion == accountSessionVersion &&
                    _currentUser != null)
                {
                    _currentUser = null;
                    hasCleared = true;
                }
            }
            return hasCleared;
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
                if (_currentUser == null && !_isAccountSessionInvalidated)
                {
                    _currentUser = new UserSessionData
                    {
                        IdUser = UnassignedUserId,
                        Username = string.Empty,
                        Email = string.Empty
                    };
                }

                return _currentUser?.IdUser ?? UnassignedUserId;
            }
        }
    }
}
