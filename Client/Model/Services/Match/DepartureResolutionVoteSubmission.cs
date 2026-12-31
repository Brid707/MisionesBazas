using System;

namespace Model.Services
{
    /// <summary>Contains a departure resolution vote to submit.</summary>
    public sealed class DepartureResolutionVoteSubmission
    {
        public string LobbyCode { get; set; }

        public Guid MatchId { get; set; }

        public int MissionAttemptId { get; set; }

        public long ExpectedMatchStateVersion { get; set; }

        public MatchDepartureVoteOption SelectedOption { get; set; }
    }
}
