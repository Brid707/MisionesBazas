namespace Model.Services
{
    /// <summary>Contains the server decision about a submitted chat message.</summary>
    public sealed class LobbyChatMessageSubmissionOutcome
    {
        public bool IsChatMessageAccepted { get; set; }

        public ChatMessageRejectionReason ChatMessageRejectionReason { get; set; }

        public ChatInfractionNotice ChatInfractionNotice { get; set; }

        public ChatAccountBanNotice ChatAccountBanNotice { get; set; }
    }
}
