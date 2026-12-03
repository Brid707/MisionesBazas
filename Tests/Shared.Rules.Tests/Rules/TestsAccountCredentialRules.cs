using NUnit.Framework;
using TrickTakingMissions.Rules.Rules;

namespace Shared.Rules.Tests.Rules
{
    [TestFixture]
    public sealed class TestsAccountCredentialRules
    {
        [TestCase("es-MX")]
        [TestCase("en-US")]
        public void IsSupportedCulture_SupportedCulture_ReturnsTrue(string culture)
        {
            bool isSupported = AccountCredentialRules.IsSupportedCulture(culture);

            Assert.That(isSupported, Is.True);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        [TestCase("es-mx")]
        [TestCase("en-us")]
        [TestCase("fr-FR")]
        [TestCase("es")]
        [TestCase(" en-US ")]
        public void IsSupportedCulture_UnsupportedCulture_ReturnsFalse(string culture)
        {
            bool isSupported = AccountCredentialRules.IsSupportedCulture(culture);

            Assert.That(isSupported, Is.False);
        }

        [Test]
        public void IsEmailValid_StandardEmailAddress_ReturnsTrue()
        {
            bool isValid = AccountCredentialRules.IsEmailValid("player@example.com");

            Assert.That(isValid, Is.True);
        }

        [Test]
        public void IsEmailValid_ExactMaximumEmailLength_ReturnsTrue()
        {
            string domain = "@example.com";
            string localPart = new string('a', AccountCredentialRules.MaximumEmailLength - domain.Length);
            string boundaryEmail = localPart + domain;

            bool isValid = AccountCredentialRules.IsEmailValid(boundaryEmail);

            Assert.That(isValid, Is.True);
        }

        [Test]
        public void IsEmailValid_ExceedingMaximumEmailLength_ReturnsFalse()
        {
            string domain = "@example.com";
            string localPart = new string('a', AccountCredentialRules.MaximumEmailLength - domain.Length + 1);
            string oversizedEmail = localPart + domain;

            bool isValid = AccountCredentialRules.IsEmailValid(oversizedEmail);

            Assert.That(isValid, Is.False);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        [TestCase("not-an-email")]
        [TestCase("user@")]
        [TestCase("@example.com")]
        [TestCase("Player <player@example.com>")]
        [TestCase(" player@example.com ")]
        public void IsEmailValid_InvalidFormatOrPadding_ReturnsFalse(string email)
        {
            bool isValid = AccountCredentialRules.IsEmailValid(email);

            Assert.That(isValid, Is.False);
        }

        [Test]
        public void IsEmailValid_ContainsCarriageReturn_ReturnsFalse()
        {
            string emailWithCarriageReturn = "player@example.com\r";

            bool isValid = AccountCredentialRules.IsEmailValid(emailWithCarriageReturn);

            Assert.That(isValid, Is.False);
        }

        [Test]
        public void IsEmailValid_ContainsLineFeed_ReturnsFalse()
        {
            string emailWithLineFeed = "player@example.com\n";

            bool isValid = AccountCredentialRules.IsEmailValid(emailWithLineFeed);

            Assert.That(isValid, Is.False);
        }

        [TestCase("Abcdef1!")]
        [TestCase("Abcdef 1")]
        public void IsPasswordValid_MinimumLengthWithDigitAndSymbol_ReturnsTrue(string password)
        {
            bool isValid = AccountCredentialRules.IsPasswordValid(password);

            Assert.That(isValid, Is.True);
        }

        [Test]
        public void IsPasswordValid_ExactMaximumLengthWithDigitAndSymbol_ReturnsTrue()
        {
            string boundaryPassword = new string('a', AccountCredentialRules.MaximumPasswordLength - 2) + "1!";

            bool isValid = AccountCredentialRules.IsPasswordValid(boundaryPassword);

            Assert.That(isValid, Is.True);
        }

        [Test]
        public void IsPasswordValid_ExceedingMaximumLength_ReturnsFalse()
        {
            string oversizedPassword = new string('a', AccountCredentialRules.MaximumPasswordLength - 1) + "1!";

            bool isValid = AccountCredentialRules.IsPasswordValid(oversizedPassword);

            Assert.That(isValid, Is.False);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("Abcde1!")]
        [TestCase("Abcdefg!")]
        [TestCase("Abcdefg1")]
        public void IsPasswordValid_MissingRequiredLengthOrCharacterClass_ReturnsFalse(string password)
        {
            bool isValid = AccountCredentialRules.IsPasswordValid(password);

            Assert.That(isValid, Is.False);
        }

        [TestCase("000000")]
        [TestCase("123456")]
        [TestCase("987654")]
        public void IsVerificationCodeValid_SixAsciiDigits_ReturnsTrue(string code)
        {
            bool isValid = AccountCredentialRules.IsVerificationCodeValid(code);

            Assert.That(isValid, Is.True);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("12345")]
        [TestCase("1234567")]
        [TestCase("12345a")]
        [TestCase("123 45")]
        public void IsVerificationCodeValid_InvalidLengthOrCharacters_ReturnsFalse(string code)
        {
            bool isValid = AccountCredentialRules.IsVerificationCodeValid(code);

            Assert.That(isValid, Is.False);
        }

        [Test]
        public void IsVerificationCodeValid_SixNonAsciiUnicodeDigits_ReturnsFalse()
        {
            string arabicIndicDigits = "\u0660\u0661\u0662\u0663\u0664\u0665";

            bool isValid = AccountCredentialRules.IsVerificationCodeValid(arabicIndicDigits);

            Assert.That(isValid, Is.False);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("invalid-email")]
        public void MaskEmail_InvalidEmail_ReturnsEmptyString(string email)
        {
            string maskedEmail = AccountCredentialRules.MaskEmail(email);

            Assert.That(maskedEmail, Is.EqualTo(string.Empty));
        }

        [TestCase("a@example.com", "***@example.com")]
        [TestCase("ab@example.com", "a***@example.com")]
        [TestCase("abc@example.com", "ab***@example.com")]
        [TestCase("abcd@example.com", "abc***@example.com")]
        [TestCase("player@example.com", "pla***@example.com")]
        public void MaskEmail_ValidEmail_MasksLocalPartUsingPrefixBound(string email, string expectedMaskedEmail)
        {
            string maskedEmail = AccountCredentialRules.MaskEmail(email);

            Assert.That(maskedEmail, Is.EqualTo(expectedMaskedEmail));
        }
    }
}
