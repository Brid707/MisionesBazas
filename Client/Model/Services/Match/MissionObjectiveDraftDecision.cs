using System;

namespace Model.Services
{
    /// <summary>Contains the server decision about an objective draft action.</summary>
    public sealed class MissionObjectiveDraftDecision
    {
        public Guid ObjectiveDraftSubmissionId { get; set; }

        public bool IsAccepted { get; set; }

        public MissionObjectiveDraftRejectionReason RejectionReason { get; set; }

        public bool HasCompletedSelectionFreeCycle { get; set; }
    }
}
