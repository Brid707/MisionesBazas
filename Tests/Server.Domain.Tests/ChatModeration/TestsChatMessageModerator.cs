using System;

using Domain;
using NUnit.Framework;

namespace Server.Domain.Tests.ChatModeration
{
    [TestFixture]
    public sealed class TestsChatMessageModerator
    {
        private const string CultureEnglish = "en-US";
        private const string CultureSpanish = "es-MX";
        private const string CensoredMaskToken = "***";

        private const string ProfanityExpression = "badword";
        private const string ThreatExpression = "menace";
        private const string AccentedSpanishExpression = "burlón";
        private const string MultiWordExpression = "two words";
        private const string ApostropheExpression = "don't";
        private const string LeetCoverageExpression = "satire";
        private const string OverlapPrefixExpression = "alpha";
        private const string OverlapPhraseExpression = "alpha beta";

        private const string CleanMessage = "Buena jugada, Capitán!";
        private const string AccentedPunctuatedMessage = "¡BURLÓN!";
        private const string ExpectedAccentedCensoredMessage = "¡" + CensoredMaskToken + "!";
        private const string EmbeddedPrefixWordMessage = "mybadword";
        private const string EmbeddedSuffixWordMessage = "badwording";
        private const string LeetObfuscatedBadwordMessage = "b@dw0rd";
        private const string FullLeetCoverageMessage = "$@7!r3";
        private const string RepeatedThreeLettersMessage = "baaadddwooord";
        private const string RepeatedFourLettersMessage = "baaaadword";
        private const string SeparatorObfuscatedMessage = "b.a_d-w*o r d";
        private const string ZeroWidthObfuscatedMessage = "ba\u200Bdword";
        private const string UppercaseLiteralBadwordMessage = "BADWORD";
        private const string MultiSpacePhraseMessage = "two   words";
        private const string RightSingleQuoteMessage = "don\u2019t";
        private const string LeftSingleQuoteMessage = "don\u2018t";
        private const string ModifierApostropheMessage = "don\u02BCt";
        private const string MultipleMatchesMessage = "hello badword and badword!";
        private const string ExpectedMultipleMatchesCensored =
            "hello " + CensoredMaskToken + " and " + CensoredMaskToken + "!";
        private const string OverlappingMatchMessage = "alpha beta";
        private const string MixedProfanityAndThreatMessage = "badword menace";

        [Test]
        public void EvaluateChatMessage_CleanMessage_ReturnsNoneCategory()
        {
            ChatMessageModerator moderator = CreateModerator(CreateExpression(ProfanityExpression, CultureEnglish,
                ChatInfractionCategory.Profanity, true));

            ChatMessageModerationDecision decision = moderator.EvaluateChatMessage(CleanMessage);

            Assert.That(decision.DetectedInfractionCategory, Is.EqualTo(ChatInfractionCategory.None));
        }

        [Test]
        public void EvaluateChatMessage_CleanMessage_PreservesOriginalMessageText()
        {
            ChatMessageModerator moderator = CreateModerator(CreateExpression(ProfanityExpression, CultureEnglish,
                ChatInfractionCategory.Profanity, true));

            ChatMessageModerationDecision decision = moderator.EvaluateChatMessage(CleanMessage);

            Assert.That(decision.CensoredChatMessageText, Is.EqualTo(CleanMessage));
        }

        [Test]
        public void EvaluateChatMessage_EmptyCatalog_ReturnsNoneCategory()
        {
            ChatMessageModerator moderator = new ChatMessageModerator(Array.Empty<ProhibitedChatExpression>());

            ChatMessageModerationDecision decision = moderator.EvaluateChatMessage(UppercaseLiteralBadwordMessage);

            Assert.That(decision.DetectedInfractionCategory, Is.EqualTo(ChatInfractionCategory.None));
        }

        [Test]
        public void EvaluateChatMessage_EmptyCatalog_PreservesOriginalMessageText()
        {
            ChatMessageModerator moderator = new ChatMessageModerator(Array.Empty<ProhibitedChatExpression>());

            ChatMessageModerationDecision decision = moderator.EvaluateChatMessage(UppercaseLiteralBadwordMessage);

            Assert.That(decision.CensoredChatMessageText, Is.EqualTo(UppercaseLiteralBadwordMessage));
        }

        [Test]
        public void EvaluateChatMessage_AccentedUppercaseMatch_ReturnsProfanityCategory()
        {
            ChatMessageModerator moderator = CreateModerator(CreateExpression(AccentedSpanishExpression,
                CultureSpanish, ChatInfractionCategory.Profanity, true));

            ChatMessageModerationDecision decision = moderator.EvaluateChatMessage(AccentedPunctuatedMessage);

            Assert.That(decision.DetectedInfractionCategory, Is.EqualTo(ChatInfractionCategory.Profanity));
        }

        [Test]
        public void EvaluateChatMessage_AccentedUppercaseMatch_MasksWordAndPreservesPunctuation()
        {
            ChatMessageModerator moderator = CreateModerator(CreateExpression(AccentedSpanishExpression,
                CultureSpanish, ChatInfractionCategory.Profanity, true));

            ChatMessageModerationDecision decision = moderator.EvaluateChatMessage(AccentedPunctuatedMessage);

            Assert.That(decision.CensoredChatMessageText, Is.EqualTo(ExpectedAccentedCensoredMessage));
        }

        [TestCase(EmbeddedPrefixWordMessage)]
        [TestCase(EmbeddedSuffixWordMessage)]
        public void EvaluateChatMessage_SubstringInsideLongerWord_ReturnsNoneCategory(string originalMessage)
        {
            ChatMessageModerator moderator = CreateModerator(CreateExpression(ProfanityExpression,
                CultureEnglish, ChatInfractionCategory.Profanity, true));

            ChatMessageModerationDecision decision = moderator.EvaluateChatMessage(originalMessage);

            Assert.That(decision.DetectedInfractionCategory, Is.EqualTo(ChatInfractionCategory.None));
        }

        [TestCase(LeetObfuscatedBadwordMessage)]
        [TestCase(RepeatedThreeLettersMessage)]
        [TestCase(SeparatorObfuscatedMessage)]
        [TestCase(ZeroWidthObfuscatedMessage)]
        public void EvaluateChatMessage_ObfuscationEnabledVariants_ReturnsProfanityCategory(string originalMessage)
        {
            ChatMessageModerator moderator = CreateModerator(CreateExpression(ProfanityExpression,
                CultureEnglish, ChatInfractionCategory.Profanity, true));

            ChatMessageModerationDecision decision = moderator.EvaluateChatMessage(originalMessage);

            Assert.That(decision.DetectedInfractionCategory, Is.EqualTo(ChatInfractionCategory.Profanity));
        }

        [TestCase(LeetObfuscatedBadwordMessage)]
        [TestCase(RepeatedThreeLettersMessage)]
        [TestCase(SeparatorObfuscatedMessage)]
        [TestCase(ZeroWidthObfuscatedMessage)]
        public void EvaluateChatMessage_ObfuscationEnabledVariants_ReplacesSpanWithSingleMask(string originalMessage)
        {
            ChatMessageModerator moderator = CreateModerator(CreateExpression(ProfanityExpression,
                CultureEnglish, ChatInfractionCategory.Profanity, true));

            ChatMessageModerationDecision decision = moderator.EvaluateChatMessage(originalMessage);

            Assert.That(decision.CensoredChatMessageText, Is.EqualTo(CensoredMaskToken));
        }

        [Test]
        public void EvaluateChatMessage_AllObfuscatedLeetSubstitutions_ReturnsProfanityCategory()
        {
            ChatMessageModerator moderator = CreateModerator(CreateExpression(LeetCoverageExpression, CultureEnglish,
                ChatInfractionCategory.Profanity, true));

            ChatMessageModerationDecision decision = moderator.EvaluateChatMessage(FullLeetCoverageMessage);

            Assert.That(decision.DetectedInfractionCategory, Is.EqualTo(ChatInfractionCategory.Profanity));
        }

        [Test]
        public void EvaluateChatMessage_FourRepeatedLettersExceedingQuantifier_ReturnsNoneCategory()
        {
            ChatMessageModerator moderator = CreateModerator(CreateExpression(ProfanityExpression, CultureEnglish,
                ChatInfractionCategory.Profanity, true));

            ChatMessageModerationDecision decision = moderator.EvaluateChatMessage(RepeatedFourLettersMessage);

            Assert.That(decision.DetectedInfractionCategory, Is.EqualTo(ChatInfractionCategory.None));
        }

        [Test]
        public void EvaluateChatMessage_ObfuscationDisabledLiteralUppercase_MasksWord()
        {
            ChatMessageModerator moderator = CreateModerator(CreateExpression(ProfanityExpression, CultureEnglish,
                ChatInfractionCategory.Profanity, false));

            ChatMessageModerationDecision decision = moderator.EvaluateChatMessage(UppercaseLiteralBadwordMessage);

            Assert.That(decision.CensoredChatMessageText, Is.EqualTo(CensoredMaskToken));
        }

        [TestCase(LeetObfuscatedBadwordMessage)]
        [TestCase(SeparatorObfuscatedMessage)]
        public void EvaluateChatMessage_ObfuscationDisabledObfuscatedInput_ReturnsNoneCategory(string originalMessage)
        {
            ChatMessageModerator moderator = CreateModerator(CreateExpression(ProfanityExpression, CultureEnglish,
                ChatInfractionCategory.Profanity, false));

            ChatMessageModerationDecision decision = moderator.EvaluateChatMessage(originalMessage);

            Assert.That(decision.DetectedInfractionCategory, Is.EqualTo(ChatInfractionCategory.None));
        }

        [Test]
        public void EvaluateChatMessage_MultiWordExpressionWithExtraSpaces_MasksEntirePhrase()
        {
            ChatMessageModerator moderator = CreateModerator(CreateExpression(MultiWordExpression, CultureEnglish,
                ChatInfractionCategory.Profanity, false));

            ChatMessageModerationDecision decision = moderator.EvaluateChatMessage(MultiSpacePhraseMessage);

            Assert.That(decision.CensoredChatMessageText, Is.EqualTo(CensoredMaskToken));
        }

        [TestCase(RightSingleQuoteMessage)]
        [TestCase(LeftSingleQuoteMessage)]
        [TestCase(ModifierApostropheMessage)]
        public void EvaluateChatMessage_ApostropheTypographyVariant_MasksExpression(string originalMessage)
        {
            ChatMessageModerator moderator = CreateModerator(CreateExpression(ApostropheExpression, CultureEnglish,
                ChatInfractionCategory.Profanity, false));

            ChatMessageModerationDecision decision = moderator.EvaluateChatMessage(originalMessage);

            Assert.That(decision.CensoredChatMessageText, Is.EqualTo(CensoredMaskToken));
        }

        [Test]
        public void EvaluateChatMessage_MultipleSeparateMatches_MasksEachOccurrenceIndependently()
        {
            ChatMessageModerator moderator = CreateModerator(CreateExpression(ProfanityExpression, CultureEnglish,
                ChatInfractionCategory.Profanity, false));

            ChatMessageModerationDecision decision = moderator.EvaluateChatMessage(MultipleMatchesMessage);

            Assert.That(decision.CensoredChatMessageText, Is.EqualTo(ExpectedMultipleMatchesCensored));
        }

        [Test]
        public void EvaluateChatMessage_OverlappingMatches_CollapsesContiguousMaskIntoSingleToken()
        {
            ChatMessageModerator moderator = CreateModerator(CreateExpression(OverlapPrefixExpression, CultureEnglish,
                ChatInfractionCategory.Profanity, false), CreateExpression(OverlapPhraseExpression, CultureEnglish,
                ChatInfractionCategory.Profanity, false));

            ChatMessageModerationDecision decision = moderator.EvaluateChatMessage(OverlappingMatchMessage);

            Assert.That(decision.CensoredChatMessageText, Is.EqualTo(CensoredMaskToken));
        }

        [Test]
        public void EvaluateChatMessage_ProfanityListedBeforeThreat_ReturnsThreatCategory()
        {
            ChatMessageModerator moderator = CreateModerator(CreateExpression(ProfanityExpression, CultureEnglish,
                ChatInfractionCategory.Profanity, false), CreateExpression(ThreatExpression, CultureEnglish,
                ChatInfractionCategory.Threat, false));

            ChatMessageModerationDecision decision = moderator.EvaluateChatMessage(MixedProfanityAndThreatMessage);

            Assert.That(decision.DetectedInfractionCategory, Is.EqualTo(ChatInfractionCategory.Threat));
        }

        [Test]
        public void EvaluateChatMessage_ThreatListedBeforeProfanity_PreservesThreatCategory()
        {
            ChatMessageModerator moderator = CreateModerator(CreateExpression(ThreatExpression, CultureEnglish,
                ChatInfractionCategory.Threat, false), CreateExpression(ProfanityExpression, CultureEnglish,
                ChatInfractionCategory.Profanity, false));

            ChatMessageModerationDecision decision = moderator.EvaluateChatMessage(MixedProfanityAndThreatMessage);

            Assert.That(decision.DetectedInfractionCategory, Is.EqualTo(ChatInfractionCategory.Threat));
        }

        private static ChatMessageModerator CreateModerator(params ProhibitedChatExpression[] expressions)
        {
            return new ChatMessageModerator(expressions);
        }

        private static ProhibitedChatExpression CreateExpression(string expressionText, string cultureName,
            ChatInfractionCategory category, bool canMatchObfuscatedLetters)
        {
            return new ProhibitedChatExpression
            {
                ExpressionText = expressionText,
                ExpressionCultureName = cultureName,
                InfractionCategory = category,
                CanMatchObfuscatedLetters = canMatchObfuscatedLetters
            };
        }
    }
}
