using System;

namespace Model.Services
{
    /// <summary>
    /// Carries the participant identifier and reason when a player leaves a lobby room.
    /// </summary>
    public sealed class PlayerLeftEventArgs : EventArgs
    {
        public PlayerLeftEventArgs(int participantUserId, string departureReason)
        {
            ParticipantUserId = participantUserId;
            DepartureReason = departureReason;
        }

        public int ParticipantUserId { get; }

        public string DepartureReason { get; }
    }
}
