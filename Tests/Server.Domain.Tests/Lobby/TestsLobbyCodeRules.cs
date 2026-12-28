using System.Collections.Generic;
using Domain;
using NUnit.Framework;

namespace Server.Domain.Tests.Lobby
{
    [TestFixture]
    public sealed class TestsLobbyCodeRules
    {
        private const int ExpectedAlphabetLength = 32;
        private const int FirstAlphabetIndex = 0;
        private const int LastAlphabetIndex = 31;

        private const string EmptyCode = "";
        private const string WhitespaceCode = "   ";
        private const string SequentialPrefixCode = "ABCDE";
        private const string RepeatedLastCharacterCode = "99999";
        private const string ValidNormalizedCode = "AB3K9";
        private const string ValidLowercasePaddedCode = "  ab3k9  ";
        private const string ValidBoundaryAlphabetCode = "A2Z9H";
        private const string ShortCode = "AB3K";
        private const string LongCode = "AB3K92";
        private const string CodeWithAmbiguousZero = "AB0K9";
        private const string CodeWithAmbiguousOne = "AB1K9";
        private const string CodeWithAmbiguousLetterI = "ABIK9";
        private const string CodeWithAmbiguousLetterO = "ABOK9";
        private const string CodeWithHyphen = "AB-K9";
        private const string CodeWithInternalSpace = "AB K9";

        private List<int> _requestedUpperBounds;

        [Test]
        public void GenerateCode_DeterministicSequence_ReturnsConfiguredCodeLength()
        {
            int nextIndex = FirstAlphabetIndex;

            string generatedCode = LobbyCodeRules.GenerateCode(_ => nextIndex++);

            Assert.That(generatedCode.Length, Is.EqualTo(LobbyCodeRules.CodeLength));
        }

        [Test]
        public void GenerateCode_DeterministicSequence_RequestsOfficialAlphabetUpperBound()
        {
            _requestedUpperBounds = new List<int>();

            LobbyCodeRules.GenerateCode(RecordUpperBound);

            Assert.That(_requestedUpperBounds, Is.All.EqualTo(ExpectedAlphabetLength));
        }

        [Test]
        public void GenerateCode_SequentialIndicesFromZero_MapsLeadingAlphabetCharacters()
        {
            int nextIndex = FirstAlphabetIndex;

            string generatedCode = LobbyCodeRules.GenerateCode(_ => nextIndex++);

            Assert.That(generatedCode, Is.EqualTo(SequentialPrefixCode));
        }

        [Test]
        public void GenerateCode_LastAlphabetIndex_MapsTrailingAlphabetCharacter()
        {
            int fixedIndex = LastAlphabetIndex;

            string generatedCode = LobbyCodeRules.GenerateCode(_ => fixedIndex);

            Assert.That(generatedCode, Is.EqualTo(RepeatedLastCharacterCode));
        }

        [Test]
        public void GenerateCode_GeneratedCandidate_SatisfiesCodeFormatRules()
        {
            int nextIndex = FirstAlphabetIndex;

            string generatedCode = LobbyCodeRules.GenerateCode(_ => nextIndex++);

            Assert.That(LobbyCodeRules.IsCodeFormatValid(generatedCode), Is.True);
        }

        [TestCase(null)]
        [TestCase(EmptyCode)]
        [TestCase(WhitespaceCode)]
        public void NormalizeCode_BlankInput_ReturnsEmptyString(string rawCode)
        {
            string candidateCode = rawCode;

            string normalizedCode = LobbyCodeRules.NormalizeCode(candidateCode);

            Assert.That(normalizedCode, Is.EqualTo(string.Empty));
        }

        [TestCase(ValidLowercasePaddedCode)]
        [TestCase(ValidNormalizedCode)]
        public void NormalizeCode_LowercaseOrPaddedCode_ReturnsTrimmedUppercaseCode(string rawCode)
        {
            string candidateCode = rawCode;

            string normalizedCode = LobbyCodeRules.NormalizeCode(candidateCode);

            Assert.That(normalizedCode, Is.EqualTo(ValidNormalizedCode));
        }

        [TestCase(ValidNormalizedCode)]
        [TestCase(ValidLowercasePaddedCode)]
        [TestCase(ValidBoundaryAlphabetCode)]
        public void IsCodeFormatValid_ValidLobbyCode_ReturnsTrue(string rawCode)
        {
            string candidateCode = rawCode;

            bool isValid = LobbyCodeRules.IsCodeFormatValid(candidateCode);

            Assert.That(isValid, Is.True);
        }

        [TestCase(null)]
        [TestCase(EmptyCode)]
        [TestCase(WhitespaceCode)]
        [TestCase(ShortCode)]
        [TestCase(LongCode)]
        [TestCase(CodeWithAmbiguousZero)]
        [TestCase(CodeWithAmbiguousOne)]
        [TestCase(CodeWithAmbiguousLetterI)]
        [TestCase(CodeWithAmbiguousLetterO)]
        [TestCase(CodeWithHyphen)]
        [TestCase(CodeWithInternalSpace)]
        public void IsCodeFormatValid_InvalidLengthOrDisallowedCharacters_ReturnsFalse(string rawCode)
        {
            string candidateCode = rawCode;

            bool isValid = LobbyCodeRules.IsCodeFormatValid(candidateCode);

            Assert.That(isValid, Is.False);
        }

        private int RecordUpperBound(int upperBound)
        {
            _requestedUpperBounds.Add(upperBound);
            return FirstAlphabetIndex;
        }
    }
}
