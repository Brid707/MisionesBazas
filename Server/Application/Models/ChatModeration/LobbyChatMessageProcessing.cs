using System;

namespace Application.Models
{
    /// <summary>Describes moderation, persistence and publication eligibility for one lobby chat submission.</summary>
    public sealed class LobbyChatMessageProcessing
    {
        private const string InvalidRejectionReasonMessage =
            "A rejected lobby chat message result must specify a non-None rejection reason.";
        private const string MissingPublishableTextMessage =
            "A publishable lobby chat message result requires non-empty censored message text.";

        private LobbyChatMessageProcessing(ChatMessageRejectionReason rejectionReason, string censoredChatMessageText,
            ChatInfractionRecord recordedChatInfraction)
        {
            CanPublishChatMessage = rejectionReason == ChatMessageRejectionReason.None &&
                recordedChatInfraction != null &&
                !recordedChatInfraction.IsRepeatedChatMessageSubmission;
            ChatMessageRejectionReason = rejectionReason;
            CensoredChatMessageText = censoredChatMessageText;
            RecordedChatInfraction = recordedChatInfraction;
        }

        public bool CanPublishChatMessage { get; }

        public ChatMessageRejectionReason ChatMessageRejectionReason { get; }

        public string CensoredChatMessageText { get; }

        public ChatInfractionRecord RecordedChatInfraction { get; }

        public static LobbyChatMessageProcessing CreateRejected(ChatMessageRejectionReason rejectionReason)
        {
            if (!Enum.IsDefined(typeof(ChatMessageRejectionReason), rejectionReason))
            {
                throw new ArgumentOutOfRangeException(nameof(rejectionReason));
            }

            if (rejectionReason == ChatMessageRejectionReason.None)
            {
                throw new ArgumentException(InvalidRejectionReasonMessage, nameof(rejectionReason));
            }

            return new LobbyChatMessageProcessing(rejectionReason, null, null);
        }

        public static LobbyChatMessageProcessing CreateEvaluated(ChatMessageRejectionReason rejectionReason,
            string censoredChatMessageText, ChatInfractionRecord recordedChatInfraction)
        {
            if (!Enum.IsDefined(typeof(ChatMessageRejectionReason), rejectionReason))
            {
                throw new ArgumentOutOfRangeException(nameof(rejectionReason));
            }

            if (recordedChatInfraction == null)
            {
                throw new ArgumentNullException(nameof(recordedChatInfraction));
            }

            bool canPublish = rejectionReason == ChatMessageRejectionReason.None &&
                !recordedChatInfraction.IsRepeatedChatMessageSubmission;
            if (canPublish && string.IsNullOrWhiteSpace(censoredChatMessageText))
            {
                throw new ArgumentException(MissingPublishableTextMessage, nameof(censoredChatMessageText));
            }

            return new LobbyChatMessageProcessing(rejectionReason, censoredChatMessageText, recordedChatInfraction);
        }
    }
}
