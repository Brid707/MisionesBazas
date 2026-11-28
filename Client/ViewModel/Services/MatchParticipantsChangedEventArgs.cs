using System;

namespace ViewModel.Services
{
    /// <summary>Carries the updated participant identifiers when a 4-player match restarts with 3 players.</summary>
    public sealed class MatchParticipantsChangedEventArgs : EventArgs
    {
        public MatchParticipantsChangedEventArgs(int[] participantUserIds)
        {
            ParticipantUserIds = participantUserIds ?? Array.Empty<int>();
        }

        public int[] ParticipantUserIds { get; }
    }
}
