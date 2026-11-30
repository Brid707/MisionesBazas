using System;
using System.Collections.Generic;

namespace Application.Models
{
    /// <summary>Holds the presence-scan outcome collected under a match lock before external probing.</summary>
    internal sealed class MatchPresenceScanSummary
    {
        public bool IsMonitorable { get; set; }

        public bool HasStateChanged { get; set; }

        public List<int> ProbeCandidateUserIds { get; } = new List<int>();

        public int[] ExpiredParticipantUserIds { get; set; } = Array.Empty<int>();

        public long CommittedMatchStateVersion { get; set; }
    }
}
