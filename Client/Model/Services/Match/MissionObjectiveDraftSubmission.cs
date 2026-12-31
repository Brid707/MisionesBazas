using System;

namespace Model.Services
{
    /// <summary>Contains an objective draft action to submit.</summary>
    public sealed class MissionObjectiveDraftSubmission
    {
        public string LobbyCode { get; set; }

        public Guid MatchId { get; set; }

        public int MissionAttemptId { get; set; }

        public Guid ObjectiveDraftSubmissionId { get; set; }

        public long ExpectedMatchStateVersion { get; set; }

        public MissionObjectiveDraftAction ObjectiveDraftAction { get; set; }

        public Guid? SelectedMissionObjectiveId { get; set; }
    }
}
