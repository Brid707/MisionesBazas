using NUnit.Framework;
using TrickTakingMissions.Rules.Rules;

namespace Shared.Rules.Tests.Rules
{
    [TestFixture]
    public sealed class TestsPlayerBiographyRules
    {
        [Test]
        public void IsBiographyValid_EmptyString_ReturnsTrue()
        {
            bool isValid = PlayerBiographyRules.IsBiographyValid(string.Empty);

            Assert.That(isValid, Is.True);
        }

        [Test]
        public void IsBiographyValid_AccentedTextWithAllowedXmlWhitespace_ReturnsTrue()
        {
            string biography = "Capitán listo\tpara la misión.\r\nSiguiente baza.";

            bool isValid = PlayerBiographyRules.IsBiographyValid(biography);

            Assert.That(isValid, Is.True);
        }

        [Test]
        public void IsBiographyValid_ExactMaximumLength_ReturnsTrue()
        {
            string biography = new string('a', PlayerBiographyRules.MaximumBiographyLength);

            bool isValid = PlayerBiographyRules.IsBiographyValid(biography);

            Assert.That(isValid, Is.True);
        }

        [Test]
        public void IsBiographyValid_ValidSurrogatePairWithinLimit_ReturnsTrue()
        {
            string biography = "Misión espacial \U0001F680 lista";

            bool isValid = PlayerBiographyRules.IsBiographyValid(biography);

            Assert.That(isValid, Is.True);
        }

        [Test]
        public void IsBiographyValid_NullBiography_ReturnsFalse()
        {
            bool isValid = PlayerBiographyRules.IsBiographyValid(null);

            Assert.That(isValid, Is.False);
        }

        [Test]
        public void IsBiographyValid_ExceedingMaximumLength_ReturnsFalse()
        {
            string biography = new string('a', PlayerBiographyRules.MaximumBiographyLength + 1);

            bool isValid = PlayerBiographyRules.IsBiographyValid(biography);

            Assert.That(isValid, Is.False);
        }

        [TestCase(0x00)]
        [TestCase(0x01)]
        [TestCase(0x0B)]
        [TestCase(0x1F)]
        public void IsBiographyValid_DisallowedXmlControlCharacter_ReturnsFalse(int controlCodePoint)
        {
            string biography = "Bio" + (char)controlCodePoint + "Text";

            bool isValid = PlayerBiographyRules.IsBiographyValid(biography);

            Assert.That(isValid, Is.False);
        }

        [Test]
        public void IsBiographyValid_LoneHighSurrogate_ReturnsFalse()
        {
            string biography = new string(new[] { '\uD83D' });

            bool isValid = PlayerBiographyRules.IsBiographyValid(biography);

            Assert.That(isValid, Is.False);
        }

        [Test]
        public void IsBiographyValid_HighSurrogateAtEndOfString_ReturnsFalse()
        {
            string biography = "Texto" + '\uD83D';

            bool isValid = PlayerBiographyRules.IsBiographyValid(biography);

            Assert.That(isValid, Is.False);
        }

        [Test]
        public void IsBiographyValid_HighSurrogateFollowedByRegularCharacter_ReturnsFalse()
        {
            string biography = new string(new[] { '\uD83D', 'A' });

            bool isValid = PlayerBiographyRules.IsBiographyValid(biography);

            Assert.That(isValid, Is.False);
        }

        [Test]
        public void IsBiographyValid_LoneLowSurrogate_ReturnsFalse()
        {
            string biography = new string(new[] { '\uDE80' });

            bool isValid = PlayerBiographyRules.IsBiographyValid(biography);

            Assert.That(isValid, Is.False);
        }

        [Test]
        public void IsBiographyValid_LowSurrogateAtStartOfString_ReturnsFalse()
        {
            string biography = '\uDE80' + "Texto";

            bool isValid = PlayerBiographyRules.IsBiographyValid(biography);

            Assert.That(isValid, Is.False);
        }

        [Test]
        public void IsBiographyValid_LowSurrogatePrecededByRegularCharacter_ReturnsFalse()
        {
            string biography = new string(new[] { 'A', '\uDE80' });

            bool isValid = PlayerBiographyRules.IsBiographyValid(biography);

            Assert.That(isValid, Is.False);
        }
    }
}
