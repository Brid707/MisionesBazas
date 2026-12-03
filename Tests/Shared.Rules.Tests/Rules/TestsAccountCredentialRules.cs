using NUnit.Framework;
using TrickTakingMissions.Rules.Rules;

namespace Shared.Rules.Tests.Rules
{
    [TestFixture]
    public sealed class TestsAccountCredentialRules
    {
        private const int OverflowDelta = 1;
        private const char EmailFillChar = 'a';
        private const char PasswordFillChar = 'a';
        private const string SpanishMexicoCulture = "es-MX";
        private const string EnglishUnitedStatesCulture = "en-US";
        private const string EmptyText = "";
        private const string WhitespaceText = "   ";
        private const string LowercaseSpanishCulture = "es-mx";
        private const string LowercaseEnglishCulture = "en-us";
        private const string FrenchCulture = "fr-FR";
        private const string LanguageOnlySpanishCulture = "es";
        private const string PaddedEnglishCulture = " en-US ";
        private const string ValidEmail = "player@example.com";
        private const string ExampleDomain = "@example.com";
        private const string NotAnEmailText = "not-an-email";
        private const string MissingDomainEmail = "user@";
        private const string DisplayNameEmail = "Player <player@example.com>";
        private const string PaddedEmail = " player@example.com ";
        private const string EmailWithCarriageReturn = "player@example.com\r";
        private const string EmailWithLineFeed = "player@example.com\n";
        private const string ValidPasswordWithSymbol = "Abcdef1!";
        private const string ValidPasswordWithSpace = "Abcdef 1";
        private const string RequiredPasswordSuffix = "1!";
        private const string TooShortPassword = "Abcde1!";
        private const string PasswordWithoutDigit = "Abcdefg!";
        private const string PasswordWithoutSymbol = "Abcdefg1";
        private const string AllZeroVerificationCode = "000000";
        private const string SequentialVerificationCode = "123456";
        private const string DescendingVerificationCode = "987654";
        private const string ShortVerificationCode = "12345";
        private const string LongVerificationCode = "1234567";
        private const string AlphanumericVerificationCode = "12345a";
        private const string SpacedVerificationCode = "123 45";
        private const string ArabicIndicVerificationCode = "\u0660\u0661\u0662\u0663\u0664\u0665";
        private const string InvalidEmailForMask = "invalid-email";
        private const string OneCharLocalEmail = "a@example.com";
        private const string OneCharMaskedEmail = "***@example.com";
        private const string TwoCharLocalEmail = "ab@example.com";
        private const string TwoCharMaskedEmail = "a***@example.com";
        private const string ThreeCharLocalEmail = "abc@example.com";
        private const string ThreeCharMaskedEmail = "ab***@example.com";
        private const string FourCharLocalEmail = "abcd@example.com";
        private const string FourCharMaskedEmail = "abc***@example.com";
        private const string PlayerMaskedEmail = "pla***@example.com";

        [TestCase(SpanishMexicoCulture)]
        [TestCase(EnglishUnitedStatesCulture)]
        public void IsSupportedCulture_SupportedCulture_ReturnsTrue(string culture)
        {
            bool isSupported = AccountCredentialRules.IsSupportedCulture(culture);

            Assert.That(isSupported, Is.True);
        }

        [TestCase(null)]
        [TestCase(EmptyText)]
        [TestCase(WhitespaceText)]
        [TestCase(LowercaseSpanishCulture)]
        [TestCase(LowercaseEnglishCulture)]
        [TestCase(FrenchCulture)]
        [TestCase(LanguageOnlySpanishCulture)]
        [TestCase(PaddedEnglishCulture)]
        public void IsSupportedCulture_UnsupportedCulture_ReturnsFalse(string culture)
        {
            bool isSupported = AccountCredentialRules.IsSupportedCulture(culture);

            Assert.That(isSupported, Is.False);
        }

        [Test]
        public void IsEmailValid_StandardEmailAddress_ReturnsTrue()
        {
            bool isValid = AccountCredentialRules.IsEmailValid(ValidEmail);

            Assert.That(isValid, Is.True);
        }

        [Test]
        public void IsEmailValid_ExactMaximumEmailLength_ReturnsTrue()
        {
            string localPart = new string(
                EmailFillChar,
                AccountCredentialRules.MaximumEmailLength - ExampleDomain.Length);
            string boundaryEmail = localPart + ExampleDomain;

            bool isValid = AccountCredentialRules.IsEmailValid(boundaryEmail);

            Assert.That(isValid, Is.True);
        }

        [Test]
        public void IsEmailValid_ExceedingMaximumEmailLength_ReturnsFalse()
        {
            string localPart = new string(
                EmailFillChar,
                AccountCredentialRules.MaximumEmailLength - ExampleDomain.Length + OverflowDelta);
            string oversizedEmail = localPart + ExampleDomain;

            bool isValid = AccountCredentialRules.IsEmailValid(oversizedEmail);

            Assert.That(isValid, Is.False);
        }

        [TestCase(null)]
        [TestCase(EmptyText)]
        [TestCase(WhitespaceText)]
        [TestCase(NotAnEmailText)]
        [TestCase(MissingDomainEmail)]
        [TestCase(ExampleDomain)]
        [TestCase(DisplayNameEmail)]
        [TestCase(PaddedEmail)]
        public void IsEmailValid_InvalidFormatOrPadding_ReturnsFalse(string email)
        {
            bool isValid = AccountCredentialRules.IsEmailValid(email);

            Assert.That(isValid, Is.False);
        }

        [Test]
        public void IsEmailValid_ContainsCarriageReturn_ReturnsFalse()
        {
            bool isValid = AccountCredentialRules.IsEmailValid(EmailWithCarriageReturn);

            Assert.That(isValid, Is.False);
        }

        [Test]
        public void IsEmailValid_ContainsLineFeed_ReturnsFalse()
        {
            bool isValid = AccountCredentialRules.IsEmailValid(EmailWithLineFeed);

            Assert.That(isValid, Is.False);
        }

        [TestCase(ValidPasswordWithSymbol)]
        [TestCase(ValidPasswordWithSpace)]
        public void IsPasswordValid_MinimumLengthWithDigitAndSymbol_ReturnsTrue(string password)
        {
            bool isValid = AccountCredentialRules.IsPasswordValid(password);

            Assert.That(isValid, Is.True);
        }

        [Test]
        public void IsPasswordValid_ExactMaximumLengthWithDigitAndSymbol_ReturnsTrue()
        {
            int prefixLength = AccountCredentialRules.MaximumPasswordLength - RequiredPasswordSuffix.Length;
            string boundaryPassword = new string(PasswordFillChar, prefixLength) + RequiredPasswordSuffix;

            bool isValid = AccountCredentialRules.IsPasswordValid(boundaryPassword);

            Assert.That(isValid, Is.True);
        }

        [Test]
        public void IsPasswordValid_ExceedingMaximumLength_ReturnsFalse()
        {
            int prefixLength =
                AccountCredentialRules.MaximumPasswordLength - RequiredPasswordSuffix.Length + OverflowDelta;
            string oversizedPassword = new string(PasswordFillChar, prefixLength) + RequiredPasswordSuffix;

            bool isValid = AccountCredentialRules.IsPasswordValid(oversizedPassword);

            Assert.That(isValid, Is.False);
        }

        [TestCase(null)]
        [TestCase(EmptyText)]
        [TestCase(TooShortPassword)]
        [TestCase(PasswordWithoutDigit)]
        [TestCase(PasswordWithoutSymbol)]
        public void IsPasswordValid_MissingRequiredLengthOrCharacterClass_ReturnsFalse(string password)
        {
            bool isValid = AccountCredentialRules.IsPasswordValid(password);

            Assert.That(isValid, Is.False);
        }

        [TestCase(AllZeroVerificationCode)]
        [TestCase(SequentialVerificationCode)]
        [TestCase(DescendingVerificationCode)]
        public void IsVerificationCodeValid_SixAsciiDigits_ReturnsTrue(string code)
        {
            bool isValid = AccountCredentialRules.IsVerificationCodeValid(code);

            Assert.That(isValid, Is.True);
        }

        [TestCase(null)]
        [TestCase(EmptyText)]
        [TestCase(ShortVerificationCode)]
        [TestCase(LongVerificationCode)]
        [TestCase(AlphanumericVerificationCode)]
        [TestCase(SpacedVerificationCode)]
        public void IsVerificationCodeValid_InvalidLengthOrCharacters_ReturnsFalse(string code)
        {
            bool isValid = AccountCredentialRules.IsVerificationCodeValid(code);

            Assert.That(isValid, Is.False);
        }

        [Test]
        public void IsVerificationCodeValid_SixNonAsciiUnicodeDigits_ReturnsFalse()
        {
            bool isValid = AccountCredentialRules.IsVerificationCodeValid(ArabicIndicVerificationCode);

            Assert.That(isValid, Is.False);
        }

        [TestCase(null)]
        [TestCase(EmptyText)]
        [TestCase(InvalidEmailForMask)]
        public void MaskEmail_InvalidEmail_ReturnsEmptyString(string email)
        {
            string maskedEmail = AccountCredentialRules.MaskEmail(email);

            Assert.That(maskedEmail, Is.EqualTo(string.Empty));
        }

        [TestCase(OneCharLocalEmail, OneCharMaskedEmail)]
        [TestCase(TwoCharLocalEmail, TwoCharMaskedEmail)]
        [TestCase(ThreeCharLocalEmail, ThreeCharMaskedEmail)]
        [TestCase(FourCharLocalEmail, FourCharMaskedEmail)]
        [TestCase(ValidEmail, PlayerMaskedEmail)]
        public void MaskEmail_ValidEmail_MasksLocalPartUsingPrefixBound(string email, string expectedMaskedEmail)
        {
            string maskedEmail = AccountCredentialRules.MaskEmail(email);

            Assert.That(maskedEmail, Is.EqualTo(expectedMaskedEmail));
        }
    }
}
