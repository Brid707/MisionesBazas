using NUnit.Framework;
using TrickTakingMissions.Rules.Rules;

namespace Shared.Rules.Tests.Rules
{
    [TestFixture]
    public sealed class TestsPlayerProfileLookupRules
    {
        [TestCase(1, null)]
        [TestCase(42, "")]
        public void IsProfileLookupValid_PositiveUserIdWithoutUsername_ReturnsTrue(
            int profileOwnerUserId,
            string profileOwnerUsername)
        {
            bool isValid = PlayerProfileLookupRules.IsProfileLookupValid(profileOwnerUserId, profileOwnerUsername);

            Assert.That(isValid, Is.True);
        }

        [TestCase(1, "player")]
        [TestCase(42, " ")]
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
            bool isValid = PlayerProfileLookupRules.IsProfileLookupValid(0, "a");

            Assert.That(isValid, Is.True);
        }

        [Test]
        public void IsProfileLookupValid_ZeroUserIdWithExactMaximumUsernameLength_ReturnsTrue()
        {
            string boundaryUsername = new string('u', PlayerProfileLookupRules.MaximumProfileUsernameLength);

            bool isValid = PlayerProfileLookupRules.IsProfileLookupValid(0, boundaryUsername);

            Assert.That(isValid, Is.True);
        }

        [Test]
        public void IsProfileLookupValid_ZeroUserIdWithOversizedUsername_ReturnsFalse()
        {
            string oversizedUsername = new string('u', PlayerProfileLookupRules.MaximumProfileUsernameLength + 1);

            bool isValid = PlayerProfileLookupRules.IsProfileLookupValid(0, oversizedUsername);

            Assert.That(isValid, Is.False);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        public void IsProfileLookupValid_ZeroUserIdWithBlankUsername_ReturnsFalse(string profileOwnerUsername)
        {
            bool isValid = PlayerProfileLookupRules.IsProfileLookupValid(0, profileOwnerUsername);

            Assert.That(isValid, Is.False);
        }

        [TestCase(-1, null)]
        [TestCase(-1, "")]
        [TestCase(-1, "player")]
        public void IsProfileLookupValid_NegativeUserId_ReturnsFalse(
            int profileOwnerUserId,
            string profileOwnerUsername)
        {
            bool isValid = PlayerProfileLookupRules.IsProfileLookupValid(profileOwnerUserId, profileOwnerUsername);

            Assert.That(isValid, Is.False);
        }
    }
}
