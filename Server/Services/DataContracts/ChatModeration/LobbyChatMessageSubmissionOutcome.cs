using System;
using System.Runtime.Serialization;

namespace Services.DataContracts
{
    /// <summary>Describes committed processing of a particular submission, not delivery to every recipient.</summary>
    [DataContract]
    public sealed class LobbyChatMessageSubmissionOutcome
    {
        private const string InconsistentStateMessage =
            "A chat outcome is accepted only without a rejection reason, with an infraction notice and without a ban.";

        private LobbyChatMessageSubmissionOutcome(LobbyChatMessageRejectionReason rejectionReason)
        {
            ChatMessageRejectionReason = rejectionReason;
            IsChatMessageAccepted = rejectionReason == LobbyChatMessageRejectionReason.None;
        }

        [DataMember(Order = 1)]
        public Guid ChatMessageSubmissionId { get; private set; }

        [DataMember(Order = 2)]
        public bool IsChatMessageAccepted { get; private set; }

        [DataMember(Order = 3)]
        public bool IsRepeatedChatMessageSubmission { get; private set; }

        [DataMember(Order = 4)]
        public LobbyChatMessageRejectionReason ChatMessageRejectionReason { get; private set; }

        [DataMember(Order = 5)]
        public ChatInfractionNotice ChatInfractionNotice { get; private set; }

        [DataMember(Order = 6)]
        public ChatAccountBanNotice ChatAccountBanNotice { get; private set; }

        /// <summary>Creates the outcome of a submission rejected before its infractions were recorded.</summary>
        internal static LobbyChatMessageSubmissionOutcome CreateRejected(Guid chatMessageSubmissionId,
            LobbyChatMessageRejectionReason rejectionReason)
        {
            var rejectedOutcome = new LobbyChatMessageSubmissionOutcome(rejectionReason)
            {
                ChatMessageSubmissionId = chatMessageSubmissionId
            };
            rejectedOutcome.EnsureConsistentState();
            return rejectedOutcome;
        }

        /// <summary>Creates the outcome of a moderated submission; it is accepted when there is no rejection.</summary>
        internal static LobbyChatMessageSubmissionOutcome CreateEvaluated(
            LobbyChatMessageRejectionReason rejectionReason, ChatInfractionNotice infractionNotice, bool isRepeated)
        {
            if (infractionNotice == null)
            {
                throw new ArgumentNullException(nameof(infractionNotice));
            }

            return new LobbyChatMessageSubmissionOutcome(rejectionReason)
            {
                ChatMessageSubmissionId = infractionNotice.ChatMessageSubmissionId,
                ChatInfractionNotice = infractionNotice,
                IsRepeatedChatMessageSubmission = isRepeated
            };
        }

        /// <summary>Adds the ban confirmed for the sender; accepted submissions cannot carry one.</summary>
        internal void AttachAccountBan(ChatAccountBanNotice accountBanNotice)
        {
            ChatAccountBanNotice = accountBanNotice;
            EnsureConsistentState();
        }

        [OnDeserialized]
        private void ValidateDeserializedState(StreamingContext context)
        {
            EnsureConsistentState();
        }

        private void EnsureConsistentState()
        {
            bool hasRejectionReason = ChatMessageRejectionReason != LobbyChatMessageRejectionReason.None;
            bool isAcceptanceSupported = !IsChatMessageAccepted ||
                (ChatInfractionNotice != null && ChatAccountBanNotice == null);
            if (IsChatMessageAccepted == hasRejectionReason || !isAcceptanceSupported)
            {
                throw new InvalidOperationException(InconsistentStateMessage);
            }
        }
    }
}
