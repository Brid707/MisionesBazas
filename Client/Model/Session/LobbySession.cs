
using System;
using Model.Services;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Model.Session
{
    /// <summary>
    /// Manages the active client-side lobby state and duplex communication channel as a thread-safe singleton.
    /// </summary>
    public sealed class LobbySession : ILobbySession
    {
        private const string ClientNotConfiguredMessage =
            "LobbySession client must be configured during App.OnStartup before being used.";
        private const string StaleLobbyStateIgnoredTemplate =
            "Ignored stale lobby snapshot with StateVersion {IncomingVersion} (current {CurrentVersion}).";
        private const string LobbySessionClearedTemplate = "Lobby session state cleared.";

        private static readonly object SyncRoot = new object();
        private static LobbySession _instance;

        private Func<ILobbyClient> _createClient;
        private ILoggerService _sessionLogger;
        private ILobbyClient _client;
        private Lobby _currentLobby;

        private LobbySession()
        {
        }

        public event EventHandler LobbyCleared;

        public static LobbySession Current
        {
            get
            {
                if (_instance == null)
                {
                    lock (SyncRoot)
                    {
                        if (_instance == null)
                        {
                            _instance = new LobbySession();
                        }
                    }
                }

                return _instance;
            }
        }

        public Lobby CurrentLobby => _currentLobby;

        public bool HasActiveLobby => _currentLobby != null;

        public ILobbyClient Client
        {
            get
            {
                lock (SyncRoot)
                {
                    if (_client == null)
                    {
                        EnsureClientConfigured();
                        _client = _createClient();
                    }

                    return _client;
                }
            }
        }

        public void ConfigureLogging(ILoggerFactory loggerFactory)
        {
            lock (SyncRoot)
            {
                _sessionLogger = loggerFactory.CreateLogger<LobbySession>();
            }
        }

        /// <summary>Sets how the lobby client is created when it is first needed.</summary>
        /// <param name="createClient">Creates the duplex lobby client.</param>
        public void ConfigureClient(Func<ILobbyClient> createClient)
        {
            lock (SyncRoot)
            {
                _createClient = createClient;
            }
        }

        public void SetLobby(Lobby lobby)
        {
            lock (SyncRoot)
            {
                bool isCurrentOrNewerRoom = _currentLobby == null || lobby == null ||
                    _currentLobby.LobbyCode != lobby.LobbyCode || lobby.StateVersion >= _currentLobby.StateVersion;
                if (isCurrentOrNewerRoom)
                {
                    _currentLobby = lobby;
                }
                else if (_currentLobby != null && lobby != null)
                {
                    _sessionLogger?.Debug(StaleLobbyStateIgnoredTemplate, lobby.StateVersion,
                        _currentLobby.StateVersion);
                }
            }
        }

        public void ClearLobby()
        {
            lock (SyncRoot)
            {
                _currentLobby = null;
                if (_client != null)
                {
                    _client.Dispose();
                    _client = null;
                }

                _sessionLogger?.Information(LobbySessionClearedTemplate);
            }

            LobbyCleared?.Invoke(this, EventArgs.Empty);
        }

        private void EnsureClientConfigured()
        {
            if (_createClient == null)
            {
                throw new InvalidOperationException(ClientNotConfiguredMessage);
            }
        }
    }
}
