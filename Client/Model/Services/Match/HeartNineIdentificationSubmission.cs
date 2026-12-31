using System;

namespace Model.Services
{
    /// <summary>Contains the ownership declaration of the heart nine to submit.</summary>
    public sealed class HeartNineIdentificationSubmission
    {
        public string LobbyCode { get; set; }

        public Guid MatchId { get; set; }

        public int MissionAttemptId { get; set; }

        public Guid MissionPreparationStageId { get; set; }

        public Guid MissionPreparationSubmissionId { get; set; }

        public long ExpectedMatchStateVersion { get; set; }
    }
}
