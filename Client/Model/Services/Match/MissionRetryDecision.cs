namespace Model.Services
{
    /// <summary>Contains the server decision about a mission retry.</summary>
    public sealed class MissionRetryDecision
    {
        public bool IsAccepted { get; set; }

        public MissionRetryRejectionReason RejectionReason { get; set; }
    }
}
