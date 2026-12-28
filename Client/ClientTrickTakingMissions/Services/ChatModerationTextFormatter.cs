using System;
using System.Globalization;
using Model.GameServices;
using View.Properties.Langs;

namespace View.Services
{
    /// <summary>Formats localized moderation notices using positional resource placeholders.</summary>
    public static class ChatModerationTextFormatter
    {
        private const string ChatResourcePrefix = "Chat_Error_";
        private const string AccountBannedResourceKey = "Chat_Error_AccountBanned";
        private const string PermanentAccountBanResourceKey = "Chat_Message_PermanentAccountBan";
        private const string TemporaryBanExpiredResourceKey = "Chat_Message_TemporaryBanExpired";
        private const string GeneralShortDateTimeFormat = "g";

        public static string FormatSubmissionFeedback(LobbyChatMessageSubmissionOutcome chatMessageSubmissionOutcome)
        {
            string localizedChatFeedback = string.Empty;
            if (chatMessageSubmissionOutcome != null)
            {
                if (chatMessageSubmissionOutcome.ChatMessageRejectionReason != ChatMessageRejectionReason.None)
                {
                    localizedChatFeedback = GetChatResource(
                        CreateRejectionResourceKey(chatMessageSubmissionOutcome.ChatMessageRejectionReason));
                }
                else if (chatMessageSubmissionOutcome.ChatInfractionNotice?.CurrentMessageInfractionPoints > 0)
                {
                    localizedChatFeedback = FormatInfractionNotice(chatMessageSubmissionOutcome.ChatInfractionNotice);
                }
            }

            return localizedChatFeedback;
        }

        public static string FormatAccountBan(ChatAccountBanNotice chatAccountBanNotice)
        {
            string localizedAccountBanNotice = GetChatResource(PermanentAccountBanResourceKey);
            if (chatAccountBanNotice.ChatAccountBanType == ChatAccountBanType.Temporary)
            {
                string localBanEndText = chatAccountBanNotice.ChatAccountBanEndsAtUtc?.ToLocalTime()
                    .ToString(GeneralShortDateTimeFormat, CultureInfo.CurrentCulture) ?? string.Empty;
                TimeSpan remainingBanDuration = chatAccountBanNotice.ChatAccountBanEndsAtUtc.GetValueOrDefault() -
                    chatAccountBanNotice.EvaluatedAtUtc;
                localizedAccountBanNotice = string.Format(CultureInfo.CurrentCulture,
                    Resources.Chat_Message_TemporaryAccountBan,
                    new object[] { localBanEndText, FormatRemainingBanDuration(remainingBanDuration) });
            }

            return localizedAccountBanNotice;
        }

        private static string CreateRejectionResourceKey(ChatMessageRejectionReason rejectionReason)
        {
            return rejectionReason == ChatMessageRejectionReason.ChatAccountBanned
                ? AccountBannedResourceKey
                : ChatResourcePrefix + rejectionReason;
        }

        private static string FormatRemainingBanDuration(TimeSpan remainingBanDuration)
        {
            string remainingBanText = GetChatResource(TemporaryBanExpiredResourceKey);
            if (remainingBanDuration > TimeSpan.Zero)
            {
                remainingBanText = string.Format(CultureInfo.CurrentCulture, Resources.Chat_Label_RemainingBanDuration,
                    new object[]
                    {
                        remainingBanDuration.Days,
                        remainingBanDuration.Hours,
                        remainingBanDuration.Minutes,
                        remainingBanDuration.Seconds
                    });
            }

            return remainingBanText;
        }

        private static string FormatInfractionNotice(ChatInfractionNotice chatInfractionNotice)
        {
            return string.Format(CultureInfo.CurrentCulture, Resources.Chat_Message_InfractionWarning,
                new object[]
                {
                    chatInfractionNotice.AccumulatedChatInfractionPoints,
                    chatInfractionNotice.ChatInfractionPointThreshold,
                    chatInfractionNotice.RemainingChatInfractionPointsBeforeBan
                });
        }

        private static string GetChatResource(string chatResourceName)
        {
            return Resources.ResourceManager.GetString(chatResourceName, CultureInfo.CurrentUICulture) ??
                Resources.Common_Error_Unexpected;
        }
    }
}
