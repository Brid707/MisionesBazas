using System;
using System.Globalization;

using Model.GameServices;
using NUnit.Framework;
using View.Services;
using Resources = View.Properties.Langs.Resources;

namespace Client.View.Tests.Services
{
    [TestFixture]
    public sealed class TestsChatModerationTextFormatter
    {
        private const string SpanishCultureCode = "es-MX";
        private const string EnglishCultureCode = "en-US";
        private const string ChatErrorPrefix = "Chat_Error_";
        private const string GeneralShortDateTimeFormat = "g";

        private const int ZeroPoints = 0;
        private const int CurrentPoints = 2;
        private const int AccumulatedPoints = 4;
        private const int ThresholdPoints = 10;
        private const int RemainingPoints = 6;
        private const int UndefinedRejectionReasonValue = 999;
        private const int BaseYear = 2026;
        private const int BaseMonth = 6;
        private const int BaseDay = 15;
        private const int BaseHour = 12;
        private const int BaseMinute = 0;
        private const int BaseSecond = 0;
        private const int RemainingDays = 2;
        private const int RemainingHours = 3;
        private const int RemainingMinutes = 4;
        private const int RemainingSeconds = 5;
        private const int ExpiredOffsetMinutes = -5;

        private CultureInfo _originalCurrentCulture;
        private CultureInfo _originalCurrentUiCulture;
        private CultureInfo _originalResourceCulture;

        [SetUp]
        public void SetUp()
        {
            _originalCurrentCulture = CultureInfo.CurrentCulture;
            _originalCurrentUiCulture = CultureInfo.CurrentUICulture;
            _originalResourceCulture = Resources.Culture;
            SetActiveCulture(SpanishCultureCode);
        }

        [TearDown]
        public void TearDown()
        {
            CultureInfo.CurrentCulture = _originalCurrentCulture;
            CultureInfo.CurrentUICulture = _originalCurrentUiCulture;
            Resources.Culture = _originalResourceCulture;
        }

        [Test]
        public void FormatSubmissionFeedback_NullOutcome_ReturnsEmptyString()
        {
            LobbyChatMessageSubmissionOutcome outcome = null;

            string feedback = ChatModerationTextFormatter.FormatSubmissionFeedback(outcome);

            Assert.That(feedback, Is.EqualTo(string.Empty));
        }

        [Test]
        public void FormatSubmissionFeedback_AcceptedWithoutInfractionPoints_ReturnsEmptyString()
        {
            LobbyChatMessageSubmissionOutcome outcome = new LobbyChatMessageSubmissionOutcome
            {
                ChatMessageRejectionReason = ChatMessageRejectionReason.None,
                ChatInfractionNotice = new ChatInfractionNotice
                {
                    CurrentMessageInfractionPoints = ZeroPoints
                }
            };

            string feedback = ChatModerationTextFormatter.FormatSubmissionFeedback(outcome);

            Assert.That(feedback, Is.EqualTo(string.Empty));
        }

        [TestCase(ChatMessageRejectionReason.InvalidChatMessage)]
        [TestCase(ChatMessageRejectionReason.ChatAuthenticationRequired)]
        public void FormatSubmissionFeedback_KnownRejectionReason_ReturnsLocalizedError(
            ChatMessageRejectionReason reason)
        {
            LobbyChatMessageSubmissionOutcome outcome = new LobbyChatMessageSubmissionOutcome
            {
                ChatMessageRejectionReason = reason
            };
            string expected = Resources.ResourceManager.GetString(ChatErrorPrefix + reason,
                CultureInfo.CurrentUICulture);

            string feedback = ChatModerationTextFormatter.FormatSubmissionFeedback(outcome);

            Assert.That(!string.IsNullOrEmpty(feedback) && feedback == expected, Is.True);
        }

        [Test]
        public void FormatSubmissionFeedback_UndefinedRejectionReason_FallsBackToUnexpectedError()
        {
            LobbyChatMessageSubmissionOutcome outcome = new LobbyChatMessageSubmissionOutcome
            {
                ChatMessageRejectionReason = (ChatMessageRejectionReason)UndefinedRejectionReasonValue
            };

            string feedback = ChatModerationTextFormatter.FormatSubmissionFeedback(outcome);

            Assert.That(feedback, Is.EqualTo(Resources.Common_Error_Unexpected));
        }

        [Test]
        public void FormatSubmissionFeedback_PositiveInfractionPoints_FormatsWarningWithPointCounts()
        {
            LobbyChatMessageSubmissionOutcome outcome = new LobbyChatMessageSubmissionOutcome
            {
                ChatMessageRejectionReason = ChatMessageRejectionReason.None,
                ChatInfractionNotice = new ChatInfractionNotice
                {
                    CurrentMessageInfractionPoints = CurrentPoints,
                    AccumulatedChatInfractionPoints = AccumulatedPoints,
                    ChatInfractionPointThreshold = ThresholdPoints,
                    RemainingChatInfractionPointsBeforeBan = RemainingPoints
                }
            };
            string expected = string.Format(CultureInfo.CurrentCulture, Resources.Chat_Message_InfractionWarning,
                AccumulatedPoints, ThresholdPoints, RemainingPoints);

            string feedback = ChatModerationTextFormatter.FormatSubmissionFeedback(outcome);

            Assert.That(feedback, Is.EqualTo(expected));
        }

        [Test]
        public void FormatSubmissionFeedback_RejectionAndInfractionPresent_PrioritizesRejectionReason()
        {
            LobbyChatMessageSubmissionOutcome outcome = new LobbyChatMessageSubmissionOutcome
            {
                ChatMessageRejectionReason = ChatMessageRejectionReason.InvalidChatMessage,
                ChatInfractionNotice = new ChatInfractionNotice
                {
                    CurrentMessageInfractionPoints = CurrentPoints,
                    AccumulatedChatInfractionPoints = AccumulatedPoints,
                    ChatInfractionPointThreshold = ThresholdPoints,
                    RemainingChatInfractionPointsBeforeBan = RemainingPoints
                }
            };

            string feedback = ChatModerationTextFormatter.FormatSubmissionFeedback(outcome);

            Assert.That(feedback, Is.EqualTo(Resources.Chat_Error_InvalidChatMessage));
        }

        [Test]
        public void FormatAccountBan_PermanentBan_ReturnsPermanentBanNotice()
        {
            ChatAccountBanNotice banNotice = new ChatAccountBanNotice
            {
                ChatAccountBanType = ChatAccountBanType.Permanent
            };

            string formattedNotice = ChatModerationTextFormatter.FormatAccountBan(banNotice);

            Assert.That(formattedNotice, Is.EqualTo(Resources.Chat_Message_PermanentAccountBan));
        }

        [Test]
        public void FormatAccountBan_TemporaryBanWithRemainingTime_FormatsLocalEndAndDuration()
        {
            DateTime evaluatedAtUtc = new DateTime(BaseYear, BaseMonth, BaseDay, BaseHour, BaseMinute, BaseSecond,
                DateTimeKind.Utc);
            TimeSpan remaining = new TimeSpan(RemainingDays, RemainingHours, RemainingMinutes, RemainingSeconds);
            DateTime banEndsAtUtc = evaluatedAtUtc.Add(remaining);
            ChatAccountBanNotice banNotice = new ChatAccountBanNotice
            {
                ChatAccountBanType = ChatAccountBanType.Temporary,
                EvaluatedAtUtc = evaluatedAtUtc,
                ChatAccountBanEndsAtUtc = banEndsAtUtc
            };
            string expectedEndText = banEndsAtUtc.ToLocalTime().ToString(GeneralShortDateTimeFormat,
                CultureInfo.CurrentCulture);
            string expectedRemainingText = string.Format(CultureInfo.CurrentCulture,
                Resources.Chat_Label_RemainingBanDuration, RemainingDays, RemainingHours, RemainingMinutes,
                RemainingSeconds);
            string expected = string.Format(CultureInfo.CurrentCulture, Resources.Chat_Message_TemporaryAccountBan,
                expectedEndText, expectedRemainingText);

            string formattedNotice = ChatModerationTextFormatter.FormatAccountBan(banNotice);

            Assert.That(formattedNotice, Is.EqualTo(expected));
        }

        [Test]
        public void FormatAccountBan_TemporaryBanAlreadyExpired_IncludesExpiredBanMessage()
        {
            DateTime evaluatedAtUtc = new DateTime(BaseYear, BaseMonth, BaseDay, BaseHour, BaseMinute, BaseSecond,
                DateTimeKind.Utc);
            DateTime banEndsAtUtc = evaluatedAtUtc.AddMinutes(ExpiredOffsetMinutes);
            ChatAccountBanNotice banNotice = new ChatAccountBanNotice
            {
                ChatAccountBanType = ChatAccountBanType.Temporary,
                EvaluatedAtUtc = evaluatedAtUtc,
                ChatAccountBanEndsAtUtc = banEndsAtUtc
            };

            string formattedNotice = ChatModerationTextFormatter.FormatAccountBan(banNotice);

            Assert.That(formattedNotice, Does.Contain(Resources.Chat_Message_TemporaryBanExpired));
        }

        [Test]
        public void FormatAccountBan_TemporaryBanWithoutEndDate_FormatsExpiredDurationWithoutThrowing()
        {
            DateTime evaluatedAtUtc = new DateTime(BaseYear, BaseMonth, BaseDay, BaseHour, BaseMinute, BaseSecond,
                DateTimeKind.Utc);
            ChatAccountBanNotice banNotice = new ChatAccountBanNotice
            {
                ChatAccountBanType = ChatAccountBanType.Temporary,
                EvaluatedAtUtc = evaluatedAtUtc,
                ChatAccountBanEndsAtUtc = null
            };
            string expected = string.Format(CultureInfo.CurrentCulture, Resources.Chat_Message_TemporaryAccountBan,
                string.Empty, Resources.Chat_Message_TemporaryBanExpired);

            string formattedNotice = ChatModerationTextFormatter.FormatAccountBan(banNotice);

            Assert.That(formattedNotice, Is.EqualTo(expected));
        }

        [Test]
        public void FormatAccountBan_EnglishCultureActive_ReturnsEnglishPermanentBanNotice()
        {
            string spanishNotice = Resources.Chat_Message_PermanentAccountBan;
            SetActiveCulture(EnglishCultureCode);
            ChatAccountBanNotice banNotice = new ChatAccountBanNotice
            {
                ChatAccountBanType = ChatAccountBanType.Permanent
            };
            string expectedEnglish = Resources.ResourceManager.GetString(
                nameof(Resources.Chat_Message_PermanentAccountBan), CultureInfo.CurrentUICulture);

            string formattedNotice = ChatModerationTextFormatter.FormatAccountBan(banNotice);

            Assert.That(formattedNotice == expectedEnglish && formattedNotice != spanishNotice, Is.True);
        }

        private static void SetActiveCulture(string cultureCode)
        {
            CultureInfo culture = CultureInfo.GetCultureInfo(cultureCode);
            CultureInfo.CurrentCulture = culture;
            CultureInfo.CurrentUICulture = culture;
            Resources.Culture = culture;
        }
    }
}
