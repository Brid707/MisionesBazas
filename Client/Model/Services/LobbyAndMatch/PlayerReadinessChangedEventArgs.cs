using System;

namespace Model.Services
{
    /// <summary>
    /// Carries the updated readiness status for a lobby participant.
    /// </summary>
    public sealed class PlayerReadinessChangedEventArgs : EventArgs
    {
        public PlayerReadinessChangedEventArgs(int participantUserId, bool isReady)
        {
            ParticipantUserId = participantUserId;
            IsReady = isReady;
        }

        public int ParticipantUserId { get; }

        public bool IsReady { get; }
    }
}
