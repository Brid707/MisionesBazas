using System;

namespace Model.Services
{
    /// <summary>Contains the assignment of a mission role to submit.</summary>
    public sealed class MissionRoleAssignmentSubmission
    {
        public string LobbyCode { get; set; }

        public Guid MatchId { get; set; }

        public int MissionAttemptId { get; set; }

        public Guid MissionPreparationStageId { get; set; }

        public Guid MissionPreparationSubmissionId { get; set; }

        public long ExpectedMatchStateVersion { get; set; }

        public int SelectedParticipantUserId { get; set; }
    }
}
