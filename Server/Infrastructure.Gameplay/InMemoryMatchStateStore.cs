using System;
using System.Collections.Generic;
using System.Linq;

using Application.Models;
using Application.Ports;

namespace Infrastructure.Gameplay
{
    /// <summary>Bounds process-local matches without evicting live hands or replay decisions.</summary>
    public sealed class InMemoryMatchStateStore : IMatchStateStore
    {
        private const int MaximumRetainedMatches = 128;
        private const string MatchCapacityReachedMessage = "MatchCapacityReached";

        private readonly Dictionary<string, MatchState> _matchesByLobbyCode =
            new Dictionary<string, MatchState>(StringComparer.OrdinalIgnoreCase);

        public MatchState GetOrCreateMatch(string lobbyCode, Func<MatchState> createMatch)
        {
            MatchState matchState;
            lock (_matchesByLobbyCode)
            {
                if (!_matchesByLobbyCode.TryGetValue(lobbyCode, out matchState))
                {
                    if (_matchesByLobbyCode.Count >= MaximumRetainedMatches)
                    {
                        throw new InvalidOperationException(MatchCapacityReachedMessage);
                    }
                    matchState = createMatch();
                    _matchesByLobbyCode.Add(lobbyCode, matchState);
                }
            }

            return matchState;
        }

        public IReadOnlyList<KeyValuePair<string, MatchState>> GetMatches()
        {
            KeyValuePair<string, MatchState>[] matches;
            lock (_matchesByLobbyCode)
            {
                matches = _matchesByLobbyCode.ToArray();
            }

            return matches;
        }

        public MatchState FindMatch(string lobbyCode)
        {
            MatchState matchState;
            lock (_matchesByLobbyCode)
            {
                _matchesByLobbyCode.TryGetValue(lobbyCode, out matchState);
            }

            return matchState;
        }

        public bool HasRemovedMatch(string lobbyCode)
        {
            bool isRemoved = false;

            if (!string.IsNullOrWhiteSpace(lobbyCode))
            {
                lock (_matchesByLobbyCode)
                {
                    isRemoved = _matchesByLobbyCode.Remove(lobbyCode);
                }
            }

            return isRemoved;
        }
    }
}
