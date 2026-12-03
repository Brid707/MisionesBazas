using NUnit.Framework;
using TrickTakingMissions.Rules.Rules;

namespace Shared.Rules.Tests.Rules
{
    [TestFixture]
    public sealed class TestsPlayerProfileLookupRules
    {
        private const int ZeroUserId = 0;
        private const int FirstPositiveUserId = 1;
        private const int SamplePositiveUserId = 42;
        private const int NegativeUserId = -1;
        private const int OverflowDelta = 1;
        private const char UsernameFillChar = 'u';
        private const string EmptyUsername = "";
        private const string SingleSpaceUsername = " ";
        private const string WhitespaceUsername = "   ";
        private const string SingleCharUsername = "a";
        private const string SampleUsername = "player";

        [TestCase(FirstPositiveUserId, null)]
        [TestCase(SamplePositiveUserId, EmptyUsername)]
        public void IsProfileLookupValid_PositiveUserIdWithoutUsername_ReturnsTrue(
            int profileOwnerUserId,
            string profileOwnerUsername)
        {
            bool isValid = PlayerProfileLookupRules.IsProfileLookupValid(profileOwnerUserId, profileOwnerUsername);

            Assert.That(isValid, Is.True);
        }

        [TestCase(FirstPositiveUserId, SampleUsername)]
        [TestCase(SamplePositiveUserId, SingleSpaceUsername)]
        public void IsProfileLookupValid_PositiveUserIdWithUsername_ReturnsFalse(
            int profileOwnerUserId,
            string profileOwnerUsername)
        {
            bool isValid = PlayerProfileLookupRules.IsProfileLookupValid(profileOwnerUserId, profileOwnerUsername);

            Assert.That(isValid, Is.False);
        }

        [Test]
        public void IsProfileLookupValid_ZeroUserIdWithSingleCharacterUsername_ReturnsTrue()
        {
            bool isValid = PlayerProfileLookupRules.IsProfileLookupValid(ZeroUserId, SingleCharUsername);

            Assert.That(isValid, Is.True);
        }

        [Test]
        public void IsProfileLookupValid_ZeroUserIdWithExactMaximumUsernameLength_ReturnsTrue()
        {
            string boundaryUsername = new string(
                UsernameFillChar,
                PlayerProfileLookupRules.MaximumProfileUsernameLength);

            bool isValid = PlayerProfileLookupRules.IsProfileLookupValid(ZeroUserId, boundaryUsername);

            Assert.That(isValid, Is.True);
        }

        [Test]
        public void IsProfileLookupValid_ZeroUserIdWithOversizedUsername_ReturnsFalse()
        {
            string oversizedUsername = new string(
                UsernameFillChar,
                PlayerProfileLookupRules.MaximumProfileUsernameLength + OverflowDelta);

            bool isValid = PlayerProfileLookupRules.IsProfileLookupValid(ZeroUserId, oversizedUsername);

            Assert.That(isValid, Is.False);
        }

        [TestCase(null)]
        [TestCase(EmptyUsername)]
        [TestCase(WhitespaceUsername)]
        public void IsProfileLookupValid_ZeroUserIdWithBlankUsername_ReturnsFalse(string profileOwnerUsername)
        {
            bool isValid = PlayerProfileLookupRules.IsProfileLookupValid(ZeroUserId, profileOwnerUsername);

            Assert.That(isValid, Is.False);
        }

        [TestCase(NegativeUserId, null)]
        [TestCase(NegativeUserId, EmptyUsername)]
        [TestCase(NegativeUserId, SampleUsername)]
        public void IsProfileLookupValid_NegativeUserId_ReturnsFalse(
            int profileOwnerUserId,
            string profileOwnerUsername)
        {
            bool isValid = PlayerProfileLookupRules.IsProfileLookupValid(profileOwnerUserId, profileOwnerUsername);

            Assert.That(isValid, Is.False);
        }
    }
}
