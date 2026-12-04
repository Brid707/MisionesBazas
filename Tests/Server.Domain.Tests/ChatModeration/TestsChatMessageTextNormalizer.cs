using Domain;
using NUnit.Framework;

namespace Server.Domain.Tests.ChatModeration
{
    [TestFixture]
    public sealed class TestsChatMessageTextNormalizer
    {
        private const string EmptyMessage = "";
        private const string MixedCaseMessage = "HoLa";
        private const string ExpectedLowercaseMessage = "hola";
        private const string PrecomposedAccentedMessage = "Cañón Árbol";
        private const string ExpectedUnaccentedMessage = "canon arbol";
        private const string CombiningAccentMessage = "e\u0301a";
        private const string ExpectedCombiningNormalizedMessage = "ea";
        private const string InvisibleFormatCharacterMessage = "te\u200Bst";
        private const string ExpectedStrippedFormatMessage = "test";
        private const string FullwidthCompatibilityMessage = "\uFF21\uFF22";
        private const string ExpectedFullwidthNormalizedMessage = "ab";
        private const string LigatureCompatibilityMessage = "\uFB01";
        private const string ExpectedLigatureNormalizedMessage = "fi";
        private const string SimpleTwoLetterMessage = "ab";
        private const string FormatSeparatedTwoLetterMessage = "a\u200Bb";

        private static readonly int[] SimpleStarts = { 0, 1 };
        private static readonly int[] SimpleEnds = { 1, 2 };
        private static readonly int[] CombiningAccentStarts = { 0, 2 };
        private static readonly int[] CombiningAccentEnds = { 2, 3 };
        private static readonly int[] FormatSeparatedStarts = { 0, 2 };
        private static readonly int[] FormatSeparatedEnds = { 1, 3 };
        private static readonly int[] LigatureStarts = { 0, 0 };
        private static readonly int[] LigatureEnds = { 1, 1 };

        [Test]
        public void NormalizeChatMessageText_EmptyText_ReturnsEmptyComparableText()
        {
            ChatMessageTextNormalizer normalizer = new ChatMessageTextNormalizer();

            NormalizedChatMessageText normalized = normalizer.NormalizeChatMessageText(EmptyMessage);

            Assert.That(normalized.ComparableChatMessageText, Is.EqualTo(EmptyMessage));
        }

        [Test]
        public void NormalizeChatMessageText_EmptyText_ReturnsEmptyOriginalStarts()
        {
            ChatMessageTextNormalizer normalizer = new ChatMessageTextNormalizer();

            NormalizedChatMessageText normalized = normalizer.NormalizeChatMessageText(EmptyMessage);

            Assert.That(normalized.OriginalCharacterStarts, Is.Empty);
        }

        [Test]
        public void NormalizeChatMessageText_EmptyText_ReturnsEmptyOriginalEnds()
        {
            ChatMessageTextNormalizer normalizer = new ChatMessageTextNormalizer();

            NormalizedChatMessageText normalized = normalizer.NormalizeChatMessageText(EmptyMessage);

            Assert.That(normalized.OriginalCharacterEnds, Is.Empty);
        }

        [TestCase(MixedCaseMessage, ExpectedLowercaseMessage)]
        [TestCase(PrecomposedAccentedMessage, ExpectedUnaccentedMessage)]
        [TestCase(CombiningAccentMessage, ExpectedCombiningNormalizedMessage)]
        [TestCase(InvisibleFormatCharacterMessage, ExpectedStrippedFormatMessage)]
        [TestCase(FullwidthCompatibilityMessage, ExpectedFullwidthNormalizedMessage)]
        [TestCase(LigatureCompatibilityMessage, ExpectedLigatureNormalizedMessage)]
        public void NormalizeChatMessageText_UnicodeVariants_ReturnsExpectedComparableText(
            string originalMessage,
            string expectedComparableText)
        {
            ChatMessageTextNormalizer normalizer = new ChatMessageTextNormalizer();

            NormalizedChatMessageText normalized = normalizer.NormalizeChatMessageText(originalMessage);

            Assert.That(normalized.ComparableChatMessageText, Is.EqualTo(expectedComparableText));
        }

        [Test]
        public void NormalizeChatMessageText_SimpleText_PreservesOriginalCharacterStarts()
        {
            ChatMessageTextNormalizer normalizer = new ChatMessageTextNormalizer();

            NormalizedChatMessageText normalized = normalizer.NormalizeChatMessageText(SimpleTwoLetterMessage);

            Assert.That(normalized.OriginalCharacterStarts, Is.EqualTo(SimpleStarts));
        }

        [Test]
        public void NormalizeChatMessageText_SimpleText_PreservesOriginalCharacterEnds()
        {
            ChatMessageTextNormalizer normalizer = new ChatMessageTextNormalizer();

            NormalizedChatMessageText normalized = normalizer.NormalizeChatMessageText(SimpleTwoLetterMessage);

            Assert.That(normalized.OriginalCharacterEnds, Is.EqualTo(SimpleEnds));
        }

        [Test]
        public void NormalizeChatMessageText_CombiningMarkElement_PreservesOriginalCharacterStarts()
        {
            ChatMessageTextNormalizer normalizer = new ChatMessageTextNormalizer();

            NormalizedChatMessageText normalized = normalizer.NormalizeChatMessageText(CombiningAccentMessage);

            Assert.That(normalized.OriginalCharacterStarts, Is.EqualTo(CombiningAccentStarts));
        }

        [Test]
        public void NormalizeChatMessageText_CombiningMarkElement_PreservesOriginalCharacterEnds()
        {
            ChatMessageTextNormalizer normalizer = new ChatMessageTextNormalizer();

            NormalizedChatMessageText normalized = normalizer.NormalizeChatMessageText(CombiningAccentMessage);

            Assert.That(normalized.OriginalCharacterEnds, Is.EqualTo(CombiningAccentEnds));
        }

        [Test]
        public void NormalizeChatMessageText_InvisibleFormatCharacter_PreservesOriginalCharacterStarts()
        {
            ChatMessageTextNormalizer normalizer = new ChatMessageTextNormalizer();

            NormalizedChatMessageText normalized = normalizer.NormalizeChatMessageText(FormatSeparatedTwoLetterMessage);

            Assert.That(normalized.OriginalCharacterStarts, Is.EqualTo(FormatSeparatedStarts));
        }

        [Test]
        public void NormalizeChatMessageText_InvisibleFormatCharacter_PreservesOriginalCharacterEnds()
        {
            ChatMessageTextNormalizer normalizer = new ChatMessageTextNormalizer();

            NormalizedChatMessageText normalized = normalizer.NormalizeChatMessageText(FormatSeparatedTwoLetterMessage);

            Assert.That(normalized.OriginalCharacterEnds, Is.EqualTo(FormatSeparatedEnds));
        }

        [Test]
        public void NormalizeChatMessageText_ExpandedLigature_MapsNormalizedCharactersToOriginalStarts()
        {
            ChatMessageTextNormalizer normalizer = new ChatMessageTextNormalizer();

            NormalizedChatMessageText normalized = normalizer.NormalizeChatMessageText(LigatureCompatibilityMessage);

            Assert.That(normalized.OriginalCharacterStarts, Is.EqualTo(LigatureStarts));
        }

        [Test]
        public void NormalizeChatMessageText_ExpandedLigature_MapsNormalizedCharactersToOriginalEnds()
        {
            ChatMessageTextNormalizer normalizer = new ChatMessageTextNormalizer();

            NormalizedChatMessageText normalized = normalizer.NormalizeChatMessageText(LigatureCompatibilityMessage);

            Assert.That(normalized.OriginalCharacterEnds, Is.EqualTo(LigatureEnds));
        }
    }
}
