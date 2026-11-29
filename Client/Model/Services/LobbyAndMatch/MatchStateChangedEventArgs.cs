using System;

namespace Model.Services
{
    /// <summary>
    /// Carries the incremented state version when a match snapshot changes.
    /// </summary>
    public sealed class MatchStateChangedEventArgs : EventArgs
    {
        public MatchStateChangedEventArgs(long matchStateVersion)
        {
            MatchStateVersion = matchStateVersion;
        }

        public long MatchStateVersion { get; }
    }
}
