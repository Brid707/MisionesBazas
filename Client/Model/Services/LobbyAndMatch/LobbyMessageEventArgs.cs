using System;
using Model.GameServices;

namespace Model.Services
{
    /// <summary>
    /// Carries a broadcast chat message received in the lobby room.
    /// </summary>
    public sealed class LobbyMessageEventArgs : EventArgs
    {
        public LobbyMessageEventArgs(LobbyMessage message)
        {
            Message = message;
        }

        public LobbyMessage Message { get; }
    }
}
