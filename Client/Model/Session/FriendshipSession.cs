using System;
using System.Collections.Generic;
using Model.Services;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Model.Session
{
    /// <summary>
    /// Manages the active client-side social communication channels as a thread-safe singleton.
    /// </summary>
    public sealed class FriendshipSession : IFriendshipSession, IAccountAvailability
    {
        private const string ClientsNotConfiguredMessage =
            "FriendshipSession clients must be configured during App.OnStartup before being used.";
        private const string SocialSessionClearedTemplate = "Friendship session state cleared.";

        private static readonly object SyncRoot = new object();
        private static FriendshipSession _instance;

        private Func<IFriendshipClient> _createFriendshipClient;
        private Func<IFriendsRequestClient> _createRequestClient;
        private ILoggerService _sessionLogger;
        private readonly HashSet<int> _deletedAccountUserIds = new HashSet<int>();
        private IFriendshipClient _client;
        private IFriendsRequestClient _requestClient;

        private FriendshipSession()
        {
        }

        public static FriendshipSession Current
        {
            get
            {
                if (_instance == null)
                {
                    lock (SyncRoot)
                    {
                        if (_instance == null)
                        {
                            _instance = new FriendshipSession();
                        }
                    }
                }

                return _instance;
            }
        }

        public IFriendshipClient Client
        {
            get
            {
                lock (SyncRoot)
                {
                    if (_client == null)
                    {
                        EnsureClientsConfigured();
                        _client = _createFriendshipClient();
                        if (_client is IAccountDeletionNotifications notifications)
                        {
                            notifications.AccountDeleted += OnAccountDeleted;
                        }
                    }

                    return _client;
                }
            }
        }

        public IFriendsRequestClient RequestClient
        {
            get
            {
                lock (SyncRoot)
                {
                    if (_requestClient == null)
                    {
                        EnsureClientsConfigured();
                        _requestClient = _createRequestClient();
                    }

                    return _requestClient;
                }
            }
        }

        public event EventHandler<AccountDeletedEventArgs> AccountDeleted;

        public event EventHandler FriendsListChanged;

        public bool IsAccountDeleted(int accountUserId)
        {
            lock (SyncRoot)
            {
                return _deletedAccountUserIds.Contains(accountUserId);
            }
        }

        private void OnAccountDeleted(object sender, AccountDeletedEventArgs e)
        {
            RecordAccountDeleted(e.AccountUserId);
        }

        public void RecordAccountDeleted(int accountUserId)
        {
            bool isNewDeletion = false;
            if (accountUserId > 0)
            {
                lock (SyncRoot)
                {
                    isNewDeletion = _deletedAccountUserIds.Add(accountUserId);
                }
            }
            if (isNewDeletion)
            {
                AccountDeleted?.Invoke(this, new AccountDeletedEventArgs(accountUserId));
            }
        }

        public void ConfigureLogging(ILoggerFactory loggerFactory)
        {
            lock (SyncRoot)
            {
                _sessionLogger = loggerFactory.CreateLogger<FriendshipSession>();
            }
        }

        /// <summary>Sets how the social clients are created when they are first needed.</summary>
        /// <param name="createFriendshipClient">Creates the duplex client for friends and invitations.</param>
        /// <param name="createRequestClient">Creates the client for friend requests.</param>
        public void ConfigureClients(Func<IFriendshipClient> createFriendshipClient,
            Func<IFriendsRequestClient> createRequestClient)
        {
            lock (SyncRoot)
            {
                _createFriendshipClient = createFriendshipClient;
                _createRequestClient = createRequestClient;
            }
        }

        public void NotifyFriendsListChanged()
        {
            FriendsListChanged?.Invoke(this, EventArgs.Empty);
        }

        public void ClearSession()
        {
            lock (SyncRoot)
            {
                if (_client != null)
                {
                    if (_client is IAccountDeletionNotifications notifications)
                    {
                        notifications.AccountDeleted -= OnAccountDeleted;
                    }
                    _client.Dispose();
                    _client = null;
                }

                if (_requestClient != null)
                {
                    _requestClient.Dispose();
                    _requestClient = null;
                }

                _sessionLogger?.Information(SocialSessionClearedTemplate);
            }
        }

        private void EnsureClientsConfigured()
        {
            if (_createFriendshipClient == null || _createRequestClient == null)
            {
                throw new InvalidOperationException(ClientsNotConfiguredMessage);
            }
        }
    }
}
