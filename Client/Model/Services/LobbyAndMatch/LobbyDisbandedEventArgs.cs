using System;

namespace Model.Services
{
    /// <summary>
    /// Carries the reason string when the server disbands a lobby room.
    /// </summary>
    public sealed class LobbyDisbandedEventArgs : EventArgs
    {
        public LobbyDisbandedEventArgs(string reason)
        {
            Reason = reason;
        }

        public string Reason { get; }
    }
}
