using System;

namespace Model.Services
{
    /// <summary>
    /// Carries the mission target when the lobby starts an active match.
    /// </summary>
    public sealed class GameStartedEventArgs : EventArgs
    {
        public GameStartedEventArgs(int targetMissions)
        {
            TargetMissions = targetMissions;
        }

        public int TargetMissions { get; }
    }
}
