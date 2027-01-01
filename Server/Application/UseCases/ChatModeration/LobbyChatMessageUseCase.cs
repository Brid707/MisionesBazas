using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Application.Models;
using Application.Ports;
using Domain;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Application
{
    /// <summary>Moderates both languages and persists every infraction before permitting publication.</summary>
    public sealed class LobbyChatMessageUseCase : ILobbyChatMessageUseCase
    {
        private const int MinimumAuditableInfractionPoints = 0;
        private const int MinimumRemainingInfractionPoints = 0;
        private const string MessageDigestSeparator = "\n";
        private const string ChatModerationMatchingTimeoutTemplate =
            "Chat moderation exceeded regex matching budget for user {UserId} in lobby {LobbyCode}. Failure " +
            "type {FailureType}.";
        private const string ChatModerationMessageTimeoutTemplate =
            "Chat moderation exceeded message budget for user {UserId} in lobby {LobbyCode}. Failure " +
            "type {FailureType}.";
        private const string ChatInfractionDetectedTemplate =
            "Chat infraction of category {InfractionCategory} detected for user {UserId} in lobby {LobbyCode}.";
        private const string ChatMessageRejectedBannedAccountTemplate =
            "Chat message rejected: user {UserId} has an active chat ban in lobby {LobbyCode}.";
        private const string ChatInfractionPersistenceFailureTemplate =
            "Aborted chat infraction recording for user {UserId} in lobby {LobbyCode} due to database failure.";

        private readonly ChatMessageModerator _chatMessageModerator;
        private readonly IChatInfractionRepository _chatInfractionRepository;
        private readonly ILoggerService _moderationLogger;
        private readonly object _cleanSubmissionGate = new object();

        // One entry per account is enough to detect replays: a client only resends its latest pending message.
        private readonly Dictionary<int, ChatInfractionSubmission> _latestCleanSubmissions =
            new Dictionary<int, ChatInfractionSubmission>();

        public LobbyChatMessageUseCase(ChatModerationPreparation moderationPreparation,
            IChatInfractionRepository chatInfractionRepository, ILoggerService moderationLogger)
        {
            _chatMessageModerator = moderationPreparation.MessageModerator;
            _chatInfractionRepository = chatInfractionRepository;
            _moderationLogger = moderationLogger;
        }

        public bool IsChatSendingAvailable => _chatMessageModerator != null;

        public LobbyChatMessageProcessing ProcessChatMessage(AuthenticatedChatMessageSubmission chatMessageSubmission)
        {
            LobbyChatMessageProcessing chatMessageProcessing = LobbyChatMessageProcessing.CreateRejected(
                ChatMessageRejectionReason.InvalidChatMessage);
            if (!IsChatSendingAvailable)
            {
                chatMessageProcessing = LobbyChatMessageProcessing.CreateRejected(
                    ChatMessageRejectionReason.ChatModerationUnavailable);
            }
            else if (IsValidChatMessageSubmission(chatMessageSubmission))
            {
                try
                {
                    chatMessageProcessing = ModerateAndRecordChatMessage(chatMessageSubmission);
                }
                catch (RegexMatchTimeoutException ex)
                {
                    _moderationLogger.Warning(ChatModerationMatchingTimeoutTemplate,
                        chatMessageSubmission.AccountUserId, chatMessageSubmission.LobbyCode, ex.GetType().Name);
                    chatMessageProcessing = LobbyChatMessageProcessing.CreateRejected(
                        ChatMessageRejectionReason.ChatModerationUnavailable);
                }
                catch (TimeoutException ex)
                {
                    _moderationLogger.Warning(ChatModerationMessageTimeoutTemplate,
                        chatMessageSubmission.AccountUserId, chatMessageSubmission.LobbyCode, ex.GetType().Name);
                    chatMessageProcessing = LobbyChatMessageProcessing.CreateRejected(
                        ChatMessageRejectionReason.ChatModerationUnavailable);
                }
                catch (ChatModerationPersistenceException ex)
                {
                    _moderationLogger.Error(ex, ChatInfractionPersistenceFailureTemplate,
                        chatMessageSubmission.AccountUserId, chatMessageSubmission.LobbyCode);
                    chatMessageProcessing = LobbyChatMessageProcessing.CreateRejected(
                        ChatMessageRejectionReason.ChatModerationUnavailable);
                }
                catch (InvalidOperationException ex)
                {
                    _moderationLogger.Error(ex, ChatInfractionPersistenceFailureTemplate,
                        chatMessageSubmission.AccountUserId, chatMessageSubmission.LobbyCode);
                    chatMessageProcessing = LobbyChatMessageProcessing.CreateRejected(
                        ChatMessageRejectionReason.ChatModerationUnavailable);
                }
            }

            return chatMessageProcessing;
        }

        private static bool IsValidChatMessageSubmission(AuthenticatedChatMessageSubmission chatMessageSubmission)
        {
            return chatMessageSubmission != null && chatMessageSubmission.AccountUserId > 0 &&
                chatMessageSubmission.ChatMessageSubmissionId != Guid.Empty &&
                !string.IsNullOrWhiteSpace(chatMessageSubmission.OriginalChatMessageText) &&
                chatMessageSubmission.OriginalChatMessageText.Length <= ChatInfractionRules.MaximumChatMessageLength;
        }

        private LobbyChatMessageProcessing ModerateAndRecordChatMessage(
            AuthenticatedChatMessageSubmission chatMessageSubmission)
        {
            ChatMessageModerationDecision moderationDecision = _chatMessageModerator.EvaluateChatMessage(
                chatMessageSubmission.OriginalChatMessageText);

            ChatInfractionSubmission infractionSubmission = new ChatInfractionSubmission
            {
                AccountUserId = chatMessageSubmission.AccountUserId,
                ChatMessageSubmissionId = chatMessageSubmission.ChatMessageSubmissionId,
                ChatMessageContentDigest = ComputeChatMessageContentDigest(chatMessageSubmission),
                DetectedInfractionCategory = moderationDecision.DetectedInfractionCategory
            };

            ChatInfractionRecord recordedChatInfraction;
            if (moderationDecision.DetectedInfractionCategory == ChatInfractionCategory.None)
            {
                recordedChatInfraction = RegisterCleanSubmission(infractionSubmission);
            }
            else
            {
                infractionSubmission.OriginalChatMessageText = chatMessageSubmission.OriginalChatMessageText;
                recordedChatInfraction = RecordChatMessageInfraction(infractionSubmission);
                _moderationLogger.Warning(ChatInfractionDetectedTemplate, moderationDecision.DetectedInfractionCategory,
                    chatMessageSubmission.AccountUserId, chatMessageSubmission.LobbyCode);
            }

            ChatMessageRejectionReason chatMessageRejectionReason = ChatMessageRejectionReason.None;
            if (recordedChatInfraction.HasConflictingChatMessageIdentifier)
            {
                chatMessageRejectionReason = ChatMessageRejectionReason.ConflictingChatMessageIdentifier;
            }
            else if (recordedChatInfraction.IsAccountBanned)
            {
                _moderationLogger.Warning(ChatMessageRejectedBannedAccountTemplate,
                    chatMessageSubmission.AccountUserId, chatMessageSubmission.LobbyCode);
                chatMessageRejectionReason = ChatMessageRejectionReason.ChatAccountBanned;
            }

            return LobbyChatMessageProcessing.CreateEvaluated(chatMessageRejectionReason,
                moderationDecision.CensoredChatMessageText, recordedChatInfraction);
        }

        private ChatInfractionRecord RegisterCleanSubmission(ChatInfractionSubmission cleanSubmission)
        {
            var cleanRecord = new ChatInfractionRecord
            {
                ChatInfractionPointThreshold = ChatInfractionRules.ChatInfractionPointThreshold,
                RemainingChatInfractionPointsBeforeBan = ChatInfractionRules.ChatInfractionPointThreshold
            };

            lock (_cleanSubmissionGate)
            {
                _latestCleanSubmissions.TryGetValue(cleanSubmission.AccountUserId,
                    out ChatInfractionSubmission latestSubmission);
                if (latestSubmission?.ChatMessageSubmissionId == cleanSubmission.ChatMessageSubmissionId)
                {
                    cleanRecord.IsRepeatedChatMessageSubmission = true;
                    cleanRecord.HasConflictingChatMessageIdentifier = latestSubmission.ChatMessageContentDigest !=
                        cleanSubmission.ChatMessageContentDigest;
                }
                else
                {
                    _latestCleanSubmissions[cleanSubmission.AccountUserId] = cleanSubmission;
                }
            }

            return cleanRecord;
        }

        private ChatInfractionRecord RecordChatMessageInfraction(ChatInfractionSubmission infractionSubmission)
        {
            return _chatInfractionRepository.ExecuteUnderAccountLock(infractionSubmission.AccountUserId,
                transactionContext => RecordInfractionUnderLock(transactionContext, infractionSubmission));
        }

        private static ChatInfractionRecord RecordInfractionUnderLock(
            IChatInfractionTransactionContext transactionContext, ChatInfractionSubmission infractionSubmission)
        {
            ChatAccountInfractionState accountState = transactionContext.LoadAccountState(
                infractionSubmission.AccountUserId);
            DateTime evaluatedAtUtc = transactionContext.GetCurrentUtcTime();

            ChatInfractionRules.ResetExpiredCycle(accountState, evaluatedAtUtc);
            ChatInfractionRecord recordedInfraction = transactionContext.FindPreviousSubmission(infractionSubmission);
            recordedInfraction.AccountInfractionState = accountState;

            bool shouldApplyInfraction = !recordedInfraction.IsRepeatedChatMessageSubmission &&
                !ChatInfractionRules.IsAccountBanned(accountState, evaluatedAtUtc);
            if (shouldApplyInfraction)
            {
                ChatInfractionRules.ApplyMessageInfraction(accountState,
                    infractionSubmission.DetectedInfractionCategory, evaluatedAtUtc);
                PersistAppliedInfraction(transactionContext, infractionSubmission, recordedInfraction);
            }

            recordedInfraction.IsAccountBanned = ChatInfractionRules.IsAccountBanned(accountState, evaluatedAtUtc);
            PopulateInfractionSummary(recordedInfraction, accountState, evaluatedAtUtc);
            transactionContext.SaveAccountState(infractionSubmission.AccountUserId, accountState);

            if (accountState.IsChatAccountPermanentlyBanned)
            {
                transactionContext.BlockAccountEmail(infractionSubmission.AccountUserId);
            }

            return recordedInfraction;
        }

        private static void PopulateInfractionSummary(ChatInfractionRecord recordedInfraction,
            ChatAccountInfractionState accountState, DateTime evaluatedAtUtc)
        {
            recordedInfraction.AccumulatedChatInfractionPoints = accountState.AccumulatedChatInfractionPoints;
            recordedInfraction.ChatInfractionPointThreshold = ChatInfractionRules.ChatInfractionPointThreshold;
            recordedInfraction.RemainingChatInfractionPointsBeforeBan = Math.Max(MinimumRemainingInfractionPoints,
                ChatInfractionRules.ChatInfractionPointThreshold - accountState.AccumulatedChatInfractionPoints);
            recordedInfraction.ThreateningChatMessageCount = accountState.ThreateningChatMessageCount;
            recordedInfraction.IsPermanentBan = accountState.IsChatAccountPermanentlyBanned;
            recordedInfraction.ChatAccountBanEndsAtUtc = accountState.ChatAccountBanEndsAtUtc;
            recordedInfraction.EvaluatedAtUtc = evaluatedAtUtc;
        }

        private static void PersistAppliedInfraction(IChatInfractionTransactionContext transactionContext,
            ChatInfractionSubmission infractionSubmission, ChatInfractionRecord recordedInfraction)
        {
            recordedInfraction.CurrentMessageInfractionPoints = ChatInfractionRules.GetMessageInfractionPoints(
                infractionSubmission.DetectedInfractionCategory);
            transactionContext.SaveSubmission(infractionSubmission, recordedInfraction);

            bool shouldAuditSanction =
                recordedInfraction.CurrentMessageInfractionPoints > MinimumAuditableInfractionPoints &&
                !string.IsNullOrEmpty(infractionSubmission.OriginalChatMessageText);
            if (shouldAuditSanction)
            {
                transactionContext.SaveSanctionAudit(infractionSubmission, recordedInfraction);
            }
        }

        private static string ComputeChatMessageContentDigest(AuthenticatedChatMessageSubmission chatMessageSubmission)
        {
            byte[] chatMessageDigest;
            using (SHA256 chatMessageHasher = SHA256.Create())
            {
                string chatMessageIdentityText = chatMessageSubmission.LobbyCode.Trim().ToUpperInvariant() +
                    MessageDigestSeparator + chatMessageSubmission.OriginalChatMessageText;
                chatMessageDigest = chatMessageHasher.ComputeHash(Encoding.UTF8.GetBytes(chatMessageIdentityText));
            }

            return Convert.ToBase64String(chatMessageDigest);
        }
    }
}
