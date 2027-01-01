
using System;
using Model.Services;

namespace Model.Session
{
    /// <summary>
    /// Abstraction of the active client-side lobby state and its duplex communication channel.
    /// </summary>
    public interface ILobbySession
    {
        Lobby CurrentLobby { get; }

        bool HasActiveLobby { get; }

        ILobbyClient Client { get; }

        /// <summary>Occurs when the local player's stay in the room ended and its client was released.</summary>
        event EventHandler LobbyCleared;

        void SetLobby(Lobby lobby);

        void ClearLobby();
    }
}
