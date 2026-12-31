using System;

namespace Model.Services
{
    /// <summary>Contains a chat message to publish; a retry reuses its identifier.</summary>
    public sealed class LobbyChatMessageSubmission
    {
        public Guid ChatMessageSubmissionId { get; set; }

        public string LobbyCode { get; set; }

        public string OriginalChatMessageText { get; set; }
    }
}
