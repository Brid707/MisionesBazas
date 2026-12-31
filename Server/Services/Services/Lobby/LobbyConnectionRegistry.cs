using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.ServiceModel;
using Application.Models;
using Application.Ports;
using Domain;
using Services.Contracts;

namespace Services.Services
{
    /// <summary>
    /// Maintains the room callbacks shared by the lobby adapters; every change and its connection version are applied
    /// under one gate, which never covers a call to a client.
    /// </summary>
    public sealed class LobbyConnectionRegistry : ILobbyConnectionRegistry
    {
        private const int MillisecondsPerSecond = 1000;
        private const int PresenceLeaseMilliseconds =
            MissionTransitionPolicy.PresenceLeaseSeconds * MillisecondsPerSecond;

        private readonly object _connectionGate = new object();
        private readonly ConcurrentDictionary<string, ConcurrentDictionary<int, ILobbyCallback>> _roomCallbacks =
            new ConcurrentDictionary<string, ConcurrentDictionary<int, ILobbyCallback>>();
        private readonly ConditionalWeakTable<ILobbyCallback, LobbyCallbackPresenceLease> _leases =
            new ConditionalWeakTable<ILobbyCallback, LobbyCallbackPresenceLease>();
        private readonly Dictionary<string, long> _roomVersions = new Dictionary<string, long>();
        private readonly IMatchClock _matchClock;
        private long _connectionVersion;

        public LobbyConnectionRegistry(IMatchClock matchClock)
        {
            _matchClock = matchClock;
        }

        public string[] GetRoomCodes()
        {
            return _roomCallbacks.Keys.ToArray();
        }

        public KeyValuePair<int, ILobbyCallback>[] GetRoomCallbacks(string lobbyCode)
        {
            KeyValuePair<int, ILobbyCallback>[] callbacks = Array.Empty<KeyValuePair<int, ILobbyCallback>>();
            if (_roomCallbacks.TryGetValue(LobbyCodeRules.NormalizeCode(lobbyCode),
                out ConcurrentDictionary<int, ILobbyCallback> participants))
            {
                callbacks = participants.ToArray();
            }

            return callbacks;
        }

        public void RegisterCallback(string lobbyCode, int participantUserId, ILobbyCallback callback)
        {
            string roomKey = LobbyCodeRules.NormalizeCode(lobbyCode);
            lock (_connectionGate)
            {
                ConcurrentDictionary<int, ILobbyCallback> participants = _roomCallbacks.GetOrAdd(roomKey,
                    _ => new ConcurrentDictionary<int, ILobbyCallback>());
                bool hasNewChannel = !participants.TryGetValue(participantUserId,
                    out ILobbyCallback previousCallback) || !ReferenceEquals(previousCallback, callback);
                participants[participantUserId] = callback;
                if (hasNewChannel)
                {
                    MarkConnectionsChanged(roomKey);
                }

                RenewLease(roomKey, callback);
            }
        }

        public void UnregisterCallback(string lobbyCode, int participantUserId)
        {
            string roomKey = LobbyCodeRules.NormalizeCode(lobbyCode);
            lock (_connectionGate)
            {
                if (_roomCallbacks.TryGetValue(roomKey, out ConcurrentDictionary<int, ILobbyCallback> participants) &&
                    participants.TryRemove(participantUserId, out ILobbyCallback _))
                {
                    MarkConnectionsChanged(roomKey);
                }
            }
        }

        public bool HasRemovedDisconnectedCallback(string lobbyCode, KeyValuePair<int, ILobbyCallback> participant)
        {
            string roomKey = LobbyCodeRules.NormalizeCode(lobbyCode);
            bool hasRemovedCallback;
            lock (_connectionGate)
            {
                hasRemovedCallback = _roomCallbacks.TryGetValue(roomKey,
                    out ConcurrentDictionary<int, ILobbyCallback> participants) &&
                    ((ICollection<KeyValuePair<int, ILobbyCallback>>)participants).Remove(participant);
                if (hasRemovedCallback)
                {
                    MarkConnectionsChanged(roomKey);
                }
            }

            return hasRemovedCallback;
        }

        public void ForgetRoom(string lobbyCode)
        {
            string roomKey = LobbyCodeRules.NormalizeCode(lobbyCode);
            lock (_connectionGate)
            {
                _roomCallbacks.TryRemove(roomKey, out ConcurrentDictionary<int, ILobbyCallback> _);
                _roomVersions.Remove(roomKey);
            }
        }

        public void RenewPresence(string lobbyCode, int participantUserId, string sessionId)
        {
            string roomKey = LobbyCodeRules.NormalizeCode(lobbyCode);
            lock (_connectionGate)
            {
                ILobbyCallback callback = FindCallback(roomKey, participantUserId);
                if (callback is IContextChannel channel && channel.SessionId == sessionId)
                {
                    RenewLease(roomKey, callback);
                }
            }
        }

        public void RecordProbeResult(string lobbyCode, KeyValuePair<int, ILobbyCallback> participant,
            bool hasResponse)
        {
            string roomKey = LobbyCodeRules.NormalizeCode(lobbyCode);
            lock (_connectionGate)
            {
                if (ReferenceEquals(FindCallback(roomKey, participant.Key), participant.Value))
                {
                    if (hasResponse)
                    {
                        RenewLease(roomKey, participant.Value);
                    }
                    else
                    {
                        MarkUnavailable(roomKey, GetLease(participant.Value));
                    }
                }
            }
        }

        public MatchParticipantPresence ReadPresence(MatchPresenceQuery query)
        {
            string roomKey = LobbyCodeRules.NormalizeCode(query.LobbyCode);
            MatchParticipantPresence presence;
            lock (_connectionGate)
            {
                int[] missingParticipants = query.ParticipantUserIds
                    .Where(participantUserId => !HasLiveCallback(roomKey, participantUserId)).ToArray();
                _roomVersions.TryGetValue(roomKey, out long connectionVersion);
                presence = new MatchParticipantPresence
                {
                    ConnectionVersion = connectionVersion,
                    MissingParticipantUserIds = missingParticipants
                };
            }

            return presence;
        }

        private bool HasLiveCallback(string roomKey, int participantUserId)
        {
            bool isLive = false;
            ILobbyCallback callback = FindCallback(roomKey, participantUserId);
            if (callback is IContextChannel channel && channel.State == CommunicationState.Opened)
            {
                LobbyCallbackPresenceLease lease = GetLease(callback);
                if (HasLeaseExpired(lease) && !lease.IsUnavailable)
                {
                    MarkUnavailable(roomKey, lease);
                }

                isLive = !lease.IsUnavailable;
            }

            return isLive;
        }

        private ILobbyCallback FindCallback(string roomKey, int participantUserId)
        {
            ILobbyCallback callback = null;
            if (_roomCallbacks.TryGetValue(roomKey, out ConcurrentDictionary<int, ILobbyCallback> participants))
            {
                participants.TryGetValue(participantUserId, out callback);
            }

            return callback;
        }

        private void RenewLease(string roomKey, ILobbyCallback callback)
        {
            LobbyCallbackPresenceLease lease = GetLease(callback);
            if (lease.IsUnavailable || HasLeaseExpired(lease))
            {
                MarkConnectionsChanged(roomKey);
            }

            lease.LastSeenMilliseconds = _matchClock.GetTimestampMilliseconds();
            lease.IsUnavailable = false;
        }

        private LobbyCallbackPresenceLease GetLease(ILobbyCallback callback)
        {
            return _leases.GetValue(callback, _ => CreateLease());
        }

        private LobbyCallbackPresenceLease CreateLease()
        {
            return new LobbyCallbackPresenceLease { LastSeenMilliseconds = _matchClock.GetTimestampMilliseconds() };
        }

        private bool HasLeaseExpired(LobbyCallbackPresenceLease lease)
        {
            return _matchClock.GetTimestampMilliseconds() - lease.LastSeenMilliseconds >= PresenceLeaseMilliseconds;
        }

        private void MarkUnavailable(string roomKey, LobbyCallbackPresenceLease lease)
        {
            lease.IsUnavailable = true;
            MarkConnectionsChanged(roomKey);
        }

        private void MarkConnectionsChanged(string roomKey)
        {
            _connectionVersion++;
            _roomVersions[roomKey] = _connectionVersion;
        }
    }
}
