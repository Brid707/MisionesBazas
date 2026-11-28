using System.Collections.Generic;
using Domain;

namespace Application.Models
{
    /// <summary>Tracks server-only state while remaining players vote after a participant leaves.</summary>
    public sealed class MatchDepartureResolutionState
    {
        public bool IsVotingActive { get; private set; }

        public int DepartedUserId { get; private set; }

        public HashSet<int> DepartedUserIds { get; } = new HashSet<int>();

        public MissionAttemptPhase PhaseBeforePause { get; private set; }

        public Dictionary<byte, DisconnectionResolutionOption> VotesBySeat { get; } =
            new Dictionary<byte, DisconnectionResolutionOption>();

        public bool HasDeparted(int participantUserId)
        {
            return DepartedUserIds.Contains(participantUserId);
        }

        public void BeginVoting(int departedUserId, MissionAttemptPhase phaseBeforePause)
        {
            IsVotingActive = true;
            DepartedUserId = departedUserId;
            DepartedUserIds.Add(departedUserId);
            PhaseBeforePause = phaseBeforePause;
            VotesBySeat.Clear();
        }

        public void MarkDeparted(int departedUserId)
        {
            DepartedUserId = departedUserId;
            DepartedUserIds.Add(departedUserId);
        }

        public void RecordVote(byte participantSeat, DisconnectionResolutionOption option)
        {
            VotesBySeat[participantSeat] = option;
        }

        public void Clear()
        {
            IsVotingActive = false;
            DepartedUserId = 0;
            DepartedUserIds.Clear();
            PhaseBeforePause = MissionAttemptPhase.RoleAndPreparation;
            VotesBySeat.Clear();
        }
    }
}
