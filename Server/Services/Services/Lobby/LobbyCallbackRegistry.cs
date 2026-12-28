using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using Services.Contracts;

namespace Services.Services
{
    /// <summary>Maintains thread-safe room callback registrations shared by lobby adapters.</summary>
    public sealed class LobbyCallbackRegistry : ILobbyCallbackRegistry
    {
        private readonly ConcurrentDictionary<string, ConcurrentDictionary<int, ILobbyCallback>> _roomCallbacks =
            new ConcurrentDictionary<string, ConcurrentDictionary<int, ILobbyCallback>>(
                StringComparer.OrdinalIgnoreCase);

        public static LobbyCallbackRegistry Shared { get; } = new LobbyCallbackRegistry();

        internal ConcurrentDictionary<string, ConcurrentDictionary<int, ILobbyCallback>> Rooms => _roomCallbacks;

        public KeyValuePair<int, ILobbyCallback>[] GetRoomCallbacks(string lobbyCode)
        {
            KeyValuePair<int, ILobbyCallback>[] callbacks = Array.Empty<KeyValuePair<int, ILobbyCallback>>();
            string roomKey = NormalizeRoomKey(lobbyCode);
            if (_roomCallbacks.TryGetValue(roomKey, out ConcurrentDictionary<int, ILobbyCallback> participants))
            {
                callbacks = participants.ToArray();
            }

            return callbacks;
        }

        private static string NormalizeRoomKey(string lobbyCode)
        {
            return string.IsNullOrWhiteSpace(lobbyCode)
                ? string.Empty
                : lobbyCode.Trim().ToUpperInvariant();
        }
    }
}
