using System;

namespace Model.Services
{
    /// <summary>Contains the assignment of the first and last tricks to submit.</summary>
    public sealed class MissionTrickDistributionSubmission
    {
        public string LobbyCode { get; set; }

        public Guid MatchId { get; set; }

        public int MissionAttemptId { get; set; }

        public Guid MissionPreparationStageId { get; set; }

        public Guid MissionPreparationSubmissionId { get; set; }

        public long ExpectedMatchStateVersion { get; set; }

        public int FirstFourTricksWinnerParticipantUserId { get; set; }

        public int LastTrickWinnerParticipantUserId { get; set; }
    }
}
