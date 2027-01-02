using Domain;
using NUnit.Framework;

namespace Server.Domain.Tests.Account
{
    [TestFixture]
    public sealed class TestsCardSkinUnlockPolicy
    {
        private const byte UnknownCardSkinId = 5;
        private const int MaximumLevel = int.MaxValue;

        [TestCase(CardSkin.Default, 1)]
        [TestCase(CardSkin.Bronze, 2)]
        [TestCase(CardSkin.Silver, 4)]
        [TestCase(CardSkin.Gold, 6)]
        [TestCase(CardSkin.Diamond, 9)]
        public void IsUnlocked_RequiredLevel_ReturnsTrue(CardSkin cardSkin, int level)
        {
            bool isUnlocked = CardSkinUnlockPolicy.IsUnlocked(cardSkin, level);

            Assert.That(isUnlocked, Is.True);
        }

        [TestCase(CardSkin.Bronze, 1)]
        [TestCase(CardSkin.Silver, 3)]
        [TestCase(CardSkin.Gold, 5)]
        [TestCase(CardSkin.Diamond, 8)]
        public void IsUnlocked_LevelBelowRequirement_ReturnsFalse(CardSkin cardSkin, int level)
        {
            bool isUnlocked = CardSkinUnlockPolicy.IsUnlocked(cardSkin, level);

            Assert.That(isUnlocked, Is.False);
        }

        [Test]
        public void IsUnlocked_UnknownSkin_ReturnsFalse()
        {
            bool isUnlocked = CardSkinUnlockPolicy.IsUnlocked((CardSkin)UnknownCardSkinId, MaximumLevel);

            Assert.That(isUnlocked, Is.False);
        }

        [TestCase((byte)CardSkin.Diamond, CardSkin.Diamond)]
        [TestCase(UnknownCardSkinId, CardSkin.Default)]
        public void ResolveStoredSkin_StoredIdentifier_ReturnsSupportedSkin(byte storedCardSkinId,
            CardSkin expectedCardSkin)
        {
            CardSkin cardSkin = CardSkinUnlockPolicy.ResolveStoredSkin(storedCardSkinId);

            Assert.That(cardSkin, Is.EqualTo(expectedCardSkin));
        }
    }
}
