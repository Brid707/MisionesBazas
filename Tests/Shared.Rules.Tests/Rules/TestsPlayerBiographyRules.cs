using NUnit.Framework;
using TrickTakingMissions.Rules.Rules;

namespace Shared.Rules.Tests.Rules
{
    [TestFixture]
    public sealed class TestsPlayerBiographyRules
    {
        private const int OverflowDelta = 1;
        private const int NullControlCodePoint = 0x00;
        private const int StartOfHeadingCodePoint = 0x01;
        private const int VerticalTabCodePoint = 0x0B;
        private const int UnitSeparatorCodePoint = 0x1F;
        private const char FillChar = 'a';
        private const char RegularLetterChar = 'A';
        private const char HighSurrogateChar = '\uD83D';
        private const char LowSurrogateChar = '\uDE80';
        private const string AccentedBiographyWithXmlWhitespace = "Capitán listo\tpara la misión.\r\nSiguiente baza.";
        private const string BiographyWithValidSurrogatePair = "Misión espacial \U0001F680 lista";
        private const string BiographyPrefix = "Bio";
        private const string BiographySuffix = "Text";
        private const string SampleText = "Text";

        [Test]
        public void IsBiographyValid_EmptyString_ReturnsTrue()
        {
            bool isValid = PlayerBiographyPolicy.IsBiographyValid(string.Empty);

            Assert.That(isValid, Is.True);
        }

        [Test]
        public void IsBiographyValid_AccentedTextWithAllowedXmlWhitespace_ReturnsTrue()
        {
            bool isValid = PlayerBiographyPolicy.IsBiographyValid(AccentedBiographyWithXmlWhitespace);

            Assert.That(isValid, Is.True);
        }

        [Test]
        public void IsBiographyValid_ExactMaximumLength_ReturnsTrue()
        {
            string biography = new string(FillChar, PlayerBiographyPolicy.MaximumBiographyLength);

            bool isValid = PlayerBiographyPolicy.IsBiographyValid(biography);

            Assert.That(isValid, Is.True);
        }

        [Test]
        public void IsBiographyValid_ValidSurrogatePairWithinLimit_ReturnsTrue()
        {
            bool isValid = PlayerBiographyPolicy.IsBiographyValid(BiographyWithValidSurrogatePair);

            Assert.That(isValid, Is.True);
        }

        [Test]
        public void IsBiographyValid_NullBiography_ReturnsFalse()
        {
            bool isValid = PlayerBiographyPolicy.IsBiographyValid(null);

            Assert.That(isValid, Is.False);
        }

        [Test]
        public void IsBiographyValid_ExceedingMaximumLength_ReturnsFalse()
        {
            string biography = new string(FillChar, PlayerBiographyPolicy.MaximumBiographyLength + OverflowDelta);

            bool isValid = PlayerBiographyPolicy.IsBiographyValid(biography);

            Assert.That(isValid, Is.False);
        }

        [TestCase(NullControlCodePoint)]
        [TestCase(StartOfHeadingCodePoint)]
        [TestCase(VerticalTabCodePoint)]
        [TestCase(UnitSeparatorCodePoint)]
        public void IsBiographyValid_DisallowedXmlControlCharacter_ReturnsFalse(int controlCodePoint)
        {
            string biography = BiographyPrefix + (char)controlCodePoint + BiographySuffix;

            bool isValid = PlayerBiographyPolicy.IsBiographyValid(biography);

            Assert.That(isValid, Is.False);
        }

        [Test]
        public void IsBiographyValid_LoneHighSurrogate_ReturnsFalse()
        {
            string biography = new string(new[] { HighSurrogateChar });

            bool isValid = PlayerBiographyPolicy.IsBiographyValid(biography);

            Assert.That(isValid, Is.False);
        }

        [Test]
        public void IsBiographyValid_HighSurrogateAtEndOfString_ReturnsFalse()
        {
            string biography = SampleText + HighSurrogateChar;

            bool isValid = PlayerBiographyPolicy.IsBiographyValid(biography);

            Assert.That(isValid, Is.False);
        }

        [Test]
        public void IsBiographyValid_HighSurrogateFollowedByRegularCharacter_ReturnsFalse()
        {
            string biography = new string(new[] { HighSurrogateChar, RegularLetterChar });

            bool isValid = PlayerBiographyPolicy.IsBiographyValid(biography);

            Assert.That(isValid, Is.False);
        }

        [Test]
        public void IsBiographyValid_LoneLowSurrogate_ReturnsFalse()
        {
            string biography = new string(new[] { LowSurrogateChar });

            bool isValid = PlayerBiographyPolicy.IsBiographyValid(biography);

            Assert.That(isValid, Is.False);
        }

        [Test]
        public void IsBiographyValid_LowSurrogateAtStartOfString_ReturnsFalse()
        {
            string biography = LowSurrogateChar + SampleText;

            bool isValid = PlayerBiographyPolicy.IsBiographyValid(biography);

            Assert.That(isValid, Is.False);
        }

        [Test]
        public void IsBiographyValid_LowSurrogatePrecededByRegularCharacter_ReturnsFalse()
        {
            string biography = new string(new[] { RegularLetterChar, LowSurrogateChar });

            bool isValid = PlayerBiographyPolicy.IsBiographyValid(biography);

            Assert.That(isValid, Is.False);
        }
    }
}
