using System.Collections.Generic;
using Application.Models;
using Services.Contracts;

namespace Services.Services
{
    /// <summary>Owns the room callbacks together with their presence leases and connection versions.</summary>
    public interface ILobbyConnectionRegistry : ILobbyCallbackRegistry
    {
        string[] GetRoomCodes();

        void RegisterCallback(string lobbyCode, int participantUserId, ILobbyCallback callback);

        void UnregisterCallback(string lobbyCode, int participantUserId);

        /// <summary>Removes the participant only while the disconnected callback is still the registered one.</summary>
        bool HasRemovedDisconnectedCallback(string lobbyCode, KeyValuePair<int, ILobbyCallback> participant);

        void ForgetRoom(string lobbyCode);

        /// <summary>Renews the lease only when the request arrived through the registered channel.</summary>
        void RenewPresence(string lobbyCode, int participantUserId, string sessionId);

        /// <summary>Applies a probe result unless the participant has already registered another callback.</summary>
        void RecordProbeResult(string lobbyCode, KeyValuePair<int, ILobbyCallback> participant, bool hasResponse);

        MatchParticipantPresence ReadPresence(MatchPresenceQuery query);
    }
}
