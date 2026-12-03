using System;

using Domain;

namespace Application.Models
{
    /// <summary>Contains the committed account state and replay disposition of a submitted chat message.</summary>
    public sealed class ChatInfractionRecord
    {
        public ChatAccountInfractionState AccountInfractionState { get; set; }

        public int CurrentMessageInfractionPoints { get; set; }

        public int AccumulatedChatInfractionPoints { get; set; }

        public int ChatInfractionPointThreshold { get; set; }

        public int RemainingChatInfractionPointsBeforeBan { get; set; }

        public int ThreateningChatMessageCount { get; set; }

        public bool IsRepeatedChatMessageSubmission { get; set; }

        public bool HasConflictingChatMessageIdentifier { get; set; }

        public bool IsAccountBanned { get; set; }

        public bool IsPermanentBan { get; set; }

        public DateTime? ChatAccountBanEndsAtUtc { get; set; }

        public DateTime EvaluatedAtUtc { get; set; }
    }
}
