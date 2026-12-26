using System;
using System.Collections.Generic;
using System.Linq;
using Application.Ports;
using Domain;

namespace Application.Models
{
    /// <summary>
    /// Represents the state and active participants of a game lobby room in the application core.
    /// </summary>
    public sealed class LobbyRoomData
    {
        private const long InitialStateVersion = 1;
        private const string MissingLobbyCodeMessage = "A lobby room requires a non-empty lobby code.";

        private readonly HashSet<int> _kickedParticipantUserIds;
        private readonly List<LobbyParticipantData> _players;

        public LobbyRoomData(string lobbyCode, LobbyParticipantData hostParticipant, LobbyConfiguration configuration)
        {
            if (string.IsNullOrWhiteSpace(lobbyCode))
            {
                throw new ArgumentException(MissingLobbyCodeMessage, nameof(lobbyCode));
            }

            if (hostParticipant == null)
            {
                throw new ArgumentNullException(nameof(hostParticipant));
            }

            if (configuration == null)
            {
                throw new ArgumentNullException(nameof(configuration));
            }

            LobbyInstanceId = Guid.NewGuid();
            LobbyCode = lobbyCode;
            HostUserId = hostParticipant.IdUser;
            TargetMissionCount = configuration.TargetMissionCount;
            PlayerLimit = configuration.PlayerLimit;
            Status = LobbyRoomRules.StatusWaiting;
            IsPrivate = configuration.IsPrivate;
            StateVersion = InitialStateVersion;
            _kickedParticipantUserIds = new HashSet<int>();
            _players = new List<LobbyParticipantData> { hostParticipant };
        }

        private LobbyRoomData(LobbyRoomData source)
        {
            LobbyInstanceId = source.LobbyInstanceId;
            LobbyCode = source.LobbyCode;
            HostUserId = source.HostUserId;
            TargetMissionCount = source.TargetMissionCount;
            PlayerLimit = source.PlayerLimit;
            Status = source.Status;
            IsPrivate = source.IsPrivate;
            StateVersion = source.StateVersion;
            _kickedParticipantUserIds = new HashSet<int>(source._kickedParticipantUserIds);
            _players = source._players.Select(CloneParticipant).ToList();
        }

        public Guid LobbyInstanceId { get; }

        public string LobbyCode { get; }

        public int HostUserId { get; private set; }

        public byte TargetMissionCount { get; private set; }

        public byte PlayerLimit { get; private set; }

        public byte Status { get; private set; }

        public bool IsInGame => Status == LobbyRoomRules.StatusInGame;

        public bool IsPrivate { get; private set; }

        public long StateVersion { get; private set; }

        public IReadOnlyList<LobbyParticipantData> Players => _players;

        public LobbyRoomData CreateSnapshot()
        {
            return new LobbyRoomData(this);
        }

        public bool IsParticipantKicked(int participantUserId)
        {
            return _kickedParticipantUserIds.Contains(participantUserId);
        }

        public void AuthorizeKickedParticipantReentry(int participantUserId)
        {
            _kickedParticipantUserIds.Remove(participantUserId);
        }

        public void AddParticipant(LobbyParticipantData participant)
        {
            if (participant == null)
            {
                throw new ArgumentNullException(nameof(participant));
            }

            _players.Add(participant);
            StateVersion++;
        }

        public void RemoveParticipant(LobbyParticipantData participant, ILobbyHostSelection hostSelection)
        {
            if (participant == null)
            {
                throw new ArgumentNullException(nameof(participant));
            }

            _players.Remove(participant);
            bool isDisbanded = _players.Count == 0;
            if (isDisbanded)
            {
                Status = LobbyRoomRules.StatusClosed;
            }
            else if (participant.IsHost && hostSelection != null)
            {
                TransferHost(hostSelection);
            }

            StateVersion++;
        }

        public void KickParticipant(LobbyParticipantData targetParticipant)
        {
            if (targetParticipant == null)
            {
                throw new ArgumentNullException(nameof(targetParticipant));
            }

            _kickedParticipantUserIds.Add(targetParticipant.IdUser);
            _players.Remove(targetParticipant);
            StateVersion++;
        }

        public void UpdateParticipantReadiness(LobbyParticipantData participant, bool isReady)
        {
            if (participant == null)
            {
                throw new ArgumentNullException(nameof(participant));
            }

            participant.IsReady = isReady;
            StateVersion++;
        }

        public void ApplyConfiguration(LobbyConfiguration configuration)
        {
            if (configuration == null)
            {
                throw new ArgumentNullException(nameof(configuration));
            }

            bool hasConfigurationChanged = TargetMissionCount != configuration.TargetMissionCount ||
                PlayerLimit != configuration.PlayerLimit ||
                IsPrivate != configuration.IsPrivate;
            if (hasConfigurationChanged)
            {
                TargetMissionCount = configuration.TargetMissionCount;
                PlayerLimit = configuration.PlayerLimit;
                IsPrivate = configuration.IsPrivate;
                foreach (LobbyParticipantData participant in _players)
                {
                    participant.IsReady = false;
                }

                StateVersion++;
            }
        }

        public void MarkMatchStarted()
        {
            Status = LobbyRoomRules.StatusInGame;
            StateVersion++;
        }

        public void CloseDisbandedRoom()
        {
            Status = LobbyRoomRules.StatusClosed;
            StateVersion++;
        }

        public void ReturnToWaiting()
        {
            Status = LobbyRoomRules.StatusWaiting;
            foreach (LobbyParticipantData participant in _players)
            {
                participant.IsReady = participant.IsHost;
            }

            StateVersion++;
        }

        private void TransferHost(ILobbyHostSelection hostSelection)
        {
            int selectedHostUserId = hostSelection.SelectHostUserId(
                _players.Select(participant => participant.IdUser).ToList());
            HostUserId = selectedHostUserId;
            foreach (LobbyParticipantData participant in _players)
            {
                participant.IsHost = participant.IdUser == selectedHostUserId;
            }
        }

        private static LobbyParticipantData CloneParticipant(LobbyParticipantData source)
        {
            return new LobbyParticipantData
            {
                IdUser = source.IdUser,
                Username = source.Username,
                IsHost = source.IsHost,
                IsReady = source.IsReady
            };
        }
    }
}
