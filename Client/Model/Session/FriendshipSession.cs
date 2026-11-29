using System;
using Model.Services;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Model.Session
{
    /// <summary>
    /// Manages the active client-side social communication channels as a thread-safe singleton.
    /// </summary>
    public sealed class FriendshipSession : IFriendshipSession
    {
        private const string LoggingNotConfiguredMessage =
            "FriendshipSession logging must be configured during App.OnStartup before creating social clients.";
        private const string SocialSessionClearedTemplate = "Friendship session state cleared.";

        private static readonly object SyncRoot = new object();
        private static FriendshipSession _instance;

        private ILoggerFactory _loggerFactory;
        private ILoggerService _sessionLogger;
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
                        EnsureLoggingConfigured();
                        _client = new FriendshipClient(_loggerFactory.CreateLogger<FriendshipClient>());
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
                        EnsureLoggingConfigured();
                        _requestClient = new FriendsRequestClient(
                            _loggerFactory.CreateLogger<FriendsRequestClient>());
                    }

                    return _requestClient;
                }
            }
        }

        public event EventHandler FriendsListChanged;

        public void ConfigureLogging(ILoggerFactory loggerFactory)
        {
            if (loggerFactory == null)
            {
                throw new ArgumentNullException(nameof(loggerFactory));
            }

            lock (SyncRoot)
            {
                _loggerFactory = loggerFactory;
                _sessionLogger = loggerFactory.CreateLogger<FriendshipSession>();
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

        private void EnsureLoggingConfigured()
        {
            if (_loggerFactory == null)
            {
                throw new InvalidOperationException(LoggingNotConfiguredMessage);
            }
        }
    }
}
