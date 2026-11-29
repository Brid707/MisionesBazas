using System;
using Model.GameServices;

namespace Model.Services
{
    /// <summary>
    /// Carries the waiting-room snapshot when an active match returns remaining players to the lobby.
    /// </summary>
    public sealed class MatchReturnedToLobbyEventArgs : EventArgs
    {
        public MatchReturnedToLobbyEventArgs(Lobby updatedLobby, int departedUserId)
        {
            UpdatedLobby = updatedLobby;
            DepartedUserId = departedUserId;
        }

        public Lobby UpdatedLobby { get; }

        public int DepartedUserId { get; }
    }
}
