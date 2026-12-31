using System;

namespace Model.Services
{
    /// <summary>Contains the server decision about a played card.</summary>
    public sealed class CardPlayDecision
    {
        public Guid CardPlaySubmissionId { get; set; }

        public bool IsAccepted { get; set; }

        public MatchRejectionReason RejectionReason { get; set; }
    }
}
