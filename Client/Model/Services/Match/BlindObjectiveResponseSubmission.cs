using System;

namespace Model.Services
{
    /// <summary>Contains the answer about the hidden objectives to submit.</summary>
    public sealed class BlindObjectiveResponseSubmission
    {
        public string LobbyCode { get; set; }

        public Guid MatchId { get; set; }

        public int MissionAttemptId { get; set; }

        public Guid MissionPreparationStageId { get; set; }

        public Guid MissionPreparationSubmissionId { get; set; }

        public long ExpectedMatchStateVersion { get; set; }

        public BlindObjectiveResponse Response { get; set; }
    }
}
