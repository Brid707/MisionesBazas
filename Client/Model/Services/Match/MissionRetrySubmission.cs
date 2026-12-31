using System;

namespace Model.Services
{
    /// <summary>Contains a mission retry confirmation to submit.</summary>
    public sealed class MissionRetrySubmission
    {
        public string LobbyCode { get; set; }

        public Guid MatchId { get; set; }

        public int MissionAttemptId { get; set; }

        public Guid MissionRetrySubmissionId { get; set; }

        public long ExpectedMatchStateVersion { get; set; }
    }
}
