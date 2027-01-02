using System;
using Domain;
using NUnit.Framework;
using TestSupport;

namespace Server.Domain.Tests.Account
{
    [TestFixture]
    public sealed class TestsCardSkinIdentifierMapper
    {
        private const byte UnknownCardSkinId = 5;

        private static readonly CardSkin[] CardSkins = (CardSkin[])Enum.GetValues(typeof(CardSkin));

        [TestCase(CardSkin.Default, 0)]
        [TestCase(CardSkin.Bronze, 1)]
        [TestCase(CardSkin.Silver, 2)]
        [TestCase(CardSkin.Gold, 3)]
        [TestCase(CardSkin.Diamond, 4)]
        public void MapToIdentifier_KnownSkin_KeepsStoredIdentifier(CardSkin cardSkin, int expectedIdentifier)
        {
            byte cardSkinId = CardSkinIdentifierMapper.MapToIdentifier(cardSkin);

            Assert.That(cardSkinId, Is.EqualTo(expectedIdentifier));
        }

        [Test]
        public void MapToIdentifier_UnknownSkin_RejectsValue()
        {
            ArgumentOutOfRangeException failure = ExceptionCapture.Capture<ArgumentOutOfRangeException>(
                () => CardSkinIdentifierMapper.MapToIdentifier((CardSkin)UnknownCardSkinId));

            Assert.That(failure, Is.Not.Null);
        }

        [TestCaseSource(nameof(CardSkins))]
        public void FindByIdentifier_MappedSkin_ReturnsSameSkin(CardSkin cardSkin)
        {
            CardSkin? foundCardSkin =
                CardSkinIdentifierMapper.FindByIdentifier(CardSkinIdentifierMapper.MapToIdentifier(cardSkin));

            Assert.That(foundCardSkin, Is.EqualTo(cardSkin));
        }

        [Test]
        public void FindByIdentifier_UnknownIdentifier_ReturnsNull()
        {
            CardSkin? foundCardSkin = CardSkinIdentifierMapper.FindByIdentifier(UnknownCardSkinId);

            Assert.That(foundCardSkin, Is.Null);
        }
    }
}
