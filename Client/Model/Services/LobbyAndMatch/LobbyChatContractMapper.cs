using System.Collections.Generic;
using ChatAccountBanNoticeContract = Model.GameServices.ChatAccountBanNotice;
using ChatAccountBanTypeContract = Model.GameServices.ChatAccountBanType;
using ChatInfractionNoticeContract = Model.GameServices.ChatInfractionNotice;
using ChatMessageRejectionReasonContract = Model.GameServices.ChatMessageRejectionReason;
using LobbyChatMessageSubmissionContract = Model.GameServices.LobbyChatMessageSubmission;
using LobbyChatMessageSubmissionOutcomeContract = Model.GameServices.LobbyChatMessageSubmissionOutcome;
using LobbyMessageContract = Model.GameServices.LobbyMessage;

namespace Model.Services
{
    /// <summary>Translates the lobby chat and moderation contracts to client models and back.</summary>
    internal static class LobbyChatContractMapper
    {
        private static readonly IReadOnlyDictionary<ChatMessageRejectionReasonContract, ChatMessageRejectionReason>
            RejectionReasonsByContract = new Dictionary<ChatMessageRejectionReasonContract, ChatMessageRejectionReason>
            {
                { ChatMessageRejectionReasonContract.None, ChatMessageRejectionReason.None },
                {
                    ChatMessageRejectionReasonContract.InvalidChatMessage,
                    ChatMessageRejectionReason.InvalidChatMessage
                },
                {
                    ChatMessageRejectionReasonContract.ChatAuthenticationRequired,
                    ChatMessageRejectionReason.ChatAuthenticationRequired
                },
                {
                    ChatMessageRejectionReasonContract.ChatParticipantNotInLobby,
                    ChatMessageRejectionReason.ChatParticipantNotInLobby
                },
                {
                    ChatMessageRejectionReasonContract.ChatStorageUnavailable,
                    ChatMessageRejectionReason.ChatStorageUnavailable
                },
                {
                    ChatMessageRejectionReasonContract.ChatModerationUnavailable,
                    ChatMessageRejectionReason.ChatModerationUnavailable
                },
                {
                    ChatMessageRejectionReasonContract.ConflictingChatMessageIdentifier,
                    ChatMessageRejectionReason.ConflictingChatMessageIdentifier
                },
                { ChatMessageRejectionReasonContract.ChatAccountBanned, ChatMessageRejectionReason.ChatAccountBanned },
                {
                    ChatMessageRejectionReasonContract.ChatDeliveryUnknown,
                    ChatMessageRejectionReason.ChatDeliveryUnknown
                }
            };

        private static readonly IReadOnlyDictionary<ChatAccountBanTypeContract, ChatAccountBanType>
            AccountBanTypesByContract = new Dictionary<ChatAccountBanTypeContract, ChatAccountBanType>
            {
                { ChatAccountBanTypeContract.Unspecified, ChatAccountBanType.Unspecified },
                { ChatAccountBanTypeContract.Temporary, ChatAccountBanType.Temporary },
                { ChatAccountBanTypeContract.Permanent, ChatAccountBanType.Permanent }
            };

        public static LobbyMessage MapMessage(LobbyMessageContract message)
        {
            LobbyMessage mappedMessage = null;
            if (message != null)
            {
                mappedMessage = new LobbyMessage
                {
                    SenderUserId = message.SenderUserId,
                    SenderUsername = message.SenderUsername,
                    Message = message.Message
                };
            }
            return mappedMessage;
        }

        public static LobbyChatMessageSubmissionOutcome MapSubmissionOutcome(
            LobbyChatMessageSubmissionOutcomeContract outcome)
        {
            LobbyChatMessageSubmissionOutcome mappedOutcome = null;
            if (outcome != null)
            {
                mappedOutcome = new LobbyChatMessageSubmissionOutcome
                {
                    IsChatMessageAccepted = outcome.IsChatMessageAccepted,
                    ChatMessageRejectionReason = MapRejectionReason(outcome.ChatMessageRejectionReason),
                    ChatInfractionNotice = MapInfractionNotice(outcome.ChatInfractionNotice),
                    ChatAccountBanNotice = MapAccountBanNotice(outcome.ChatAccountBanNotice)
                };
            }
            return mappedOutcome;
        }

        public static ChatAccountBanNotice MapAccountBanNotice(ChatAccountBanNoticeContract notice)
        {
            ChatAccountBanNotice mappedNotice = null;
            if (notice != null)
            {
                mappedNotice = new ChatAccountBanNotice
                {
                    ChatAccountBanType = MapAccountBanType(notice.ChatAccountBanType),
                    ChatAccountBanEndsAtUtc = notice.ChatAccountBanEndsAtUtc,
                    EvaluatedAtUtc = notice.EvaluatedAtUtc
                };
            }
            return mappedNotice;
        }

        public static LobbyChatMessageSubmissionContract MapToContract(LobbyChatMessageSubmission submission)
        {
            return new LobbyChatMessageSubmissionContract
            {
                ChatMessageSubmissionId = submission.ChatMessageSubmissionId,
                LobbyCode = submission.LobbyCode,
                OriginalChatMessageText = submission.OriginalChatMessageText
            };
        }

        private static ChatInfractionNotice MapInfractionNotice(ChatInfractionNoticeContract notice)
        {
            ChatInfractionNotice mappedNotice = null;
            if (notice != null)
            {
                mappedNotice = new ChatInfractionNotice
                {
                    CurrentMessageInfractionPoints = notice.CurrentMessageInfractionPoints,
                    AccumulatedChatInfractionPoints = notice.AccumulatedChatInfractionPoints,
                    ChatInfractionPointThreshold = notice.ChatInfractionPointThreshold,
                    RemainingChatInfractionPointsBeforeBan = notice.RemainingChatInfractionPointsBeforeBan
                };
            }
            return mappedNotice;
        }

        private static ChatMessageRejectionReason MapRejectionReason(ChatMessageRejectionReasonContract rejectionReason)
        {
            return RejectionReasonsByContract.TryGetValue(rejectionReason, out ChatMessageRejectionReason mappedReason)
                ? mappedReason
                : ChatMessageRejectionReason.ChatDeliveryUnknown;
        }

        private static ChatAccountBanType MapAccountBanType(ChatAccountBanTypeContract accountBanType)
        {
            return AccountBanTypesByContract.TryGetValue(accountBanType, out ChatAccountBanType mappedType)
                ? mappedType
                : ChatAccountBanType.Unspecified;
        }
    }
}
