using Domain;
using NUnit.Framework;

namespace Server.Domain.Tests.Account
{
    [TestFixture]
    public sealed class TestsUserAccountRules
    {
        private const char ValidUsernameCharacter = 'a';
        private const char ValidHexLowerCharacter = 'a';
        private const char ValidHexUpperCharacter = 'F';
        private const char InvalidHexCharacter = 'g';
        private const int LengthOffsetOne = 1;

        private const string EmptyText = "";
        private const string WhitespaceText = "   ";
        private const string PaddingSpaces = "  ";
        private const string ValidMixedUsername = "Player_01-MX";
        private const string ValidPaddedUsername = "  Player_01  ";
        private const string ShortPaddedUsername = "  ab  ";
        private const string UsernameWithInternalSpace = "Player One";
        private const string UsernameWithDot = "Player.One";
        private const string UsernameWithAtSymbol = "Player@1";
        private const string UsernameWithAccent = "Jugadór";

        private const string ValidEmailDomain = "@example.com";
        private const string ValidStandardEmail = "player@example.com";
        private const string ValidPaddedEmail = "  player@example.com  ";
        private const string EmailWithoutAtSymbol = "player.example.com";
        private const string EmailWithoutDomainDot = "player@localhost";
        private const string EmailWithDoubleAtSymbol = "a@b@example.com";
        private const string EmailWithInternalSpace = "player name@example.com";
        private const string EmailWithoutLocalPart = "@example.com";
        private const string EmailWithoutDomainPart = "player@";

        [Test]
        public void IsUsernameValid_ExactMinimumLength_ReturnsTrue()
        {
            string username = new string(ValidUsernameCharacter, UserAccountRules.MinimumUsernameLength);

            bool isValid = UserAccountRules.IsUsernameValid(username);

            Assert.That(isValid, Is.True);
        }

        [Test]
        public void IsUsernameValid_ExactMaximumLength_ReturnsTrue()
        {
            string username = new string(ValidUsernameCharacter, UserAccountRules.MaximumUsernameLength);

            bool isValid = UserAccountRules.IsUsernameValid(username);

            Assert.That(isValid, Is.True);
        }

        [TestCase(ValidMixedUsername)]
        [TestCase(ValidPaddedUsername)]
        public void IsUsernameValid_AllowedCharactersAndPadding_ReturnsTrue(string candidateUsername)
        {
            string username = candidateUsername;

            bool isValid = UserAccountRules.IsUsernameValid(username);

            Assert.That(isValid, Is.True);
        }

        [TestCase(null)]
        [TestCase(EmptyText)]
        [TestCase(WhitespaceText)]
        [TestCase(ShortPaddedUsername)]
        public void IsUsernameValid_BlankOrShortAfterTrim_ReturnsFalse(string candidateUsername)
        {
            string username = candidateUsername;

            bool isValid = UserAccountRules.IsUsernameValid(username);

            Assert.That(isValid, Is.False);
        }

        [Test]
        public void IsUsernameValid_BelowMinimumLength_ReturnsFalse()
        {
            string username = new string(ValidUsernameCharacter, UserAccountRules.MinimumUsernameLength -
                LengthOffsetOne);

            bool isValid = UserAccountRules.IsUsernameValid(username);

            Assert.That(isValid, Is.False);
        }

        [Test]
        public void IsUsernameValid_ExceedingMaximumLength_ReturnsFalse()
        {
            string username = new string(ValidUsernameCharacter, UserAccountRules.MaximumUsernameLength +
                LengthOffsetOne);

            bool isValid = UserAccountRules.IsUsernameValid(username);

            Assert.That(isValid, Is.False);
        }

        [TestCase(UsernameWithInternalSpace)]
        [TestCase(UsernameWithDot)]
        [TestCase(UsernameWithAtSymbol)]
        [TestCase(UsernameWithAccent)]
        public void IsUsernameValid_DisallowedCharacters_ReturnsFalse(string candidateUsername)
        {
            string username = candidateUsername;

            bool isValid = UserAccountRules.IsUsernameValid(username);

            Assert.That(isValid, Is.False);
        }

        [TestCase(ValidStandardEmail)]
        [TestCase(ValidPaddedEmail)]
        public void IsEmailValid_StandardOrPaddedEmail_ReturnsTrue(string candidateEmail)
        {
            string email = candidateEmail;

            bool isValid = UserAccountRules.IsEmailValid(email);

            Assert.That(isValid, Is.True);
        }

        [Test]
        public void IsEmailValid_ExactMaximumLength_ReturnsTrue()
        {
            int localLength = UserAccountRules.MaximumEmailLength - ValidEmailDomain.Length;
            string email = new string(ValidUsernameCharacter, localLength) + ValidEmailDomain;

            bool isValid = UserAccountRules.IsEmailValid(email);

            Assert.That(isValid, Is.True);
        }

        [Test]
        public void IsEmailValid_ExceedingMaximumLength_ReturnsFalse()
        {
            int localLength = UserAccountRules.MaximumEmailLength - ValidEmailDomain.Length + LengthOffsetOne;
            string email = new string(ValidUsernameCharacter, localLength) + ValidEmailDomain;

            bool isValid = UserAccountRules.IsEmailValid(email);

            Assert.That(isValid, Is.False);
        }

        [TestCase(null)]
        [TestCase(EmptyText)]
        [TestCase(WhitespaceText)]
        [TestCase(EmailWithoutAtSymbol)]
        [TestCase(EmailWithoutDomainDot)]
        [TestCase(EmailWithDoubleAtSymbol)]
        [TestCase(EmailWithInternalSpace)]
        [TestCase(EmailWithoutLocalPart)]
        [TestCase(EmailWithoutDomainPart)]
        public void IsEmailValid_MalformedOrBlankEmail_ReturnsFalse(string candidateEmail)
        {
            string email = candidateEmail;

            bool isValid = UserAccountRules.IsEmailValid(email);

            Assert.That(isValid, Is.False);
        }

        [Test]
        public void IsPasswordHashValid_LowercaseSha256Hex_ReturnsTrue()
        {
            string passwordHash = new string(ValidHexLowerCharacter, UserAccountRules.Sha256HashLength);

            bool isValid = UserAccountRules.IsPasswordHashValid(passwordHash);

            Assert.That(isValid, Is.True);
        }

        [Test]
        public void IsPasswordHashValid_UppercaseSha256Hex_ReturnsTrue()
        {
            string passwordHash = new string(ValidHexUpperCharacter, UserAccountRules.Sha256HashLength);

            bool isValid = UserAccountRules.IsPasswordHashValid(passwordHash);

            Assert.That(isValid, Is.True);
        }

        [Test]
        public void IsPasswordHashValid_PaddedSha256Hex_ReturnsTrue()
        {
            string hashCore = new string(ValidHexLowerCharacter, UserAccountRules.Sha256HashLength);
            string passwordHash = PaddingSpaces + hashCore + PaddingSpaces;

            bool isValid = UserAccountRules.IsPasswordHashValid(passwordHash);

            Assert.That(isValid, Is.True);
        }

        [TestCase(null)]
        [TestCase(EmptyText)]
        [TestCase(WhitespaceText)]
        public void IsPasswordHashValid_BlankHash_ReturnsFalse(string candidateHash)
        {
            string passwordHash = candidateHash;

            bool isValid = UserAccountRules.IsPasswordHashValid(passwordHash);

            Assert.That(isValid, Is.False);
        }

        [Test]
        public void IsPasswordHashValid_ShortHashLength_ReturnsFalse()
        {
            string passwordHash = new string(ValidHexLowerCharacter, UserAccountRules.Sha256HashLength -
                LengthOffsetOne);

            bool isValid = UserAccountRules.IsPasswordHashValid(passwordHash);

            Assert.That(isValid, Is.False);
        }

        [Test]
        public void IsPasswordHashValid_ExcessiveHashLength_ReturnsFalse()
        {
            string passwordHash = new string(ValidHexLowerCharacter, UserAccountRules.Sha256HashLength +
                LengthOffsetOne);

            bool isValid = UserAccountRules.IsPasswordHashValid(passwordHash);

            Assert.That(isValid, Is.False);
        }

        [Test]
        public void IsPasswordHashValid_NonHexadecimalCharacter_ReturnsFalse()
        {
            string hashPrefix = new string(ValidHexLowerCharacter, UserAccountRules.Sha256HashLength -
                LengthOffsetOne);
            string passwordHash = hashPrefix + InvalidHexCharacter;

            bool isValid = UserAccountRules.IsPasswordHashValid(passwordHash);

            Assert.That(isValid, Is.False);
        }
    }
}
