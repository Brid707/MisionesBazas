using Domain;
using NUnit.Framework;

namespace Server.Domain.Tests.Lobby
{
    [TestFixture]
    public sealed class TestsGuestIdentityRules
    {
        private const int FirstGuestId = -1;
        private const int SingleDigitGuestId = -7;
        private const int SampleGuestId = -42;
        private const int FourDigitGuestId = -1234;
        private const int WrappedRemainderGuestId = -10005;
        private const int ExactModulusMultipleGuestId = -20000;
        private const int ZeroUserId = 0;
        private const int FirstRegisteredUserId = 1;
        private const int PositiveSampleUserId = 42;

        private const string ExpectedSingleDigitGuestName = GuestIdentityRules.GuestUsernamePrefix + "0007";
        private const string ExpectedFourDigitGuestName = GuestIdentityRules.GuestUsernamePrefix + "1234";
        private const string ExpectedWrappedRemainderGuestName = GuestIdentityRules.GuestUsernamePrefix + "0005";
        private const string ExpectedZeroSuffixGuestName = GuestIdentityRules.GuestUsernamePrefix + "0000";
        private const string ExpectedPositiveSampleGuestName = GuestIdentityRules.GuestUsernamePrefix + "0042";

        [TestCase(FirstGuestId)]
        [TestCase(SampleGuestId)]
        [TestCase(int.MinValue)]
        public void IsGuestUserId_NegativeIdentifier_ReturnsTrue(int candidateUserId)
        {
            int userId = candidateUserId;

            bool isGuest = GuestIdentityRules.IsGuestUserId(userId);

            Assert.That(isGuest, Is.True);
        }

        [TestCase(ZeroUserId)]
        [TestCase(FirstRegisteredUserId)]
        [TestCase(int.MaxValue)]
        public void IsGuestUserId_NonNegativeIdentifier_ReturnsFalse(int candidateUserId)
        {
            int userId = candidateUserId;

            bool isGuest = GuestIdentityRules.IsGuestUserId(userId);

            Assert.That(isGuest, Is.False);
        }

        [TestCase(SingleDigitGuestId, ExpectedSingleDigitGuestName)]
        [TestCase(FourDigitGuestId, ExpectedFourDigitGuestName)]
        [TestCase(WrappedRemainderGuestId, ExpectedWrappedRemainderGuestName)]
        [TestCase(ExactModulusMultipleGuestId, ExpectedZeroSuffixGuestName)]
        [TestCase(ZeroUserId, ExpectedZeroSuffixGuestName)]
        [TestCase(PositiveSampleUserId, ExpectedPositiveSampleGuestName)]
        public void BuildGuestUsername_ValidIdentifier_FormatsPrefixedFourDigitSuffix(
            int candidateUserId,
            string expectedUsername)
        {
            int userId = candidateUserId;

            string guestUsername = GuestIdentityRules.BuildGuestUsername(userId);

            Assert.That(guestUsername, Is.EqualTo(expectedUsername));
        }
    }
}
