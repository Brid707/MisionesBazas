using System;
using Model.GameServices;

namespace Model.Services
{
    /// <summary>
    /// Carries participant details when a player joins a lobby room.
    /// </summary>
    public sealed class LobbyPlayerEventArgs : EventArgs
    {
        public LobbyPlayerEventArgs(LobbyPlayer player)
        {
            Player = player;
        }

        public LobbyPlayer Player { get; }
    }
}
