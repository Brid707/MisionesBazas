using System;
using NUnit.Framework;
using TrickTakingMissions.Rules.Models;
using TrickTakingMissions.Rules.Rules;

namespace Shared.Rules.Tests.Rules
{
    [TestFixture]
    public sealed class TestsLeadCardResolver
    {
        private const byte SeatZero = 0;
        private const byte SeatOne = 1;
        private const byte SeatTwo = 2;
        private const byte PlayOrderFirst = 0;
        private const byte PlayOrderSecond = 1;
        private const byte PlayOrderThird = 2;
        private const int DiamondOneCardId = 1;
        private const int DiamondTwoCardId = 2;
        private const int DiamondThreeCardId = 3;
        private const int DiamondFiveCardId = 5;
        private const int DiamondSevenCardId = 7;
        private const int ClubOneCardId = 10;
        private const int ClubThreeCardId = 12;
        private const int ClubFiveCardId = 14;
        private const int HeartOneCardId = 19;
        private const int HeartTwoCardId = 20;

        [Test]
        public void GetLeadPlay_NullTrickPlays_ReturnsNull()
        {
            TrickCardPlay leadPlay = LeadCardResolver.GetLeadPlay(null);

            Assert.That(leadPlay, Is.Null);
        }

        [Test]
        public void GetLeadPlay_EmptyTrickPlays_ReturnsNull()
        {
            TrickCardPlay[] emptyPlays = Array.Empty<TrickCardPlay>();

            TrickCardPlay leadPlay = LeadCardResolver.GetLeadPlay(emptyPlays);

            Assert.That(leadPlay, Is.Null);
        }

        [Test]
        public void GetLeadPlay_SingleTrickPlay_ReturnsThatPlay()
        {
            TrickCardPlay expectedPlay = CreatePlay(SeatOne, DiamondFiveCardId, PlayOrderFirst);
            TrickCardPlay[] trickPlays = { expectedPlay };

            TrickCardPlay leadPlay = LeadCardResolver.GetLeadPlay(trickPlays);

            Assert.That(leadPlay, Is.SameAs(expectedPlay));
        }

        [Test]
        public void GetLeadPlay_AscendingPlayOrders_ReturnsLowestPlayOrder()
        {
            TrickCardPlay firstPlay = CreatePlay(SeatZero, DiamondOneCardId, PlayOrderFirst);
            TrickCardPlay secondPlay = CreatePlay(SeatOne, ClubOneCardId, PlayOrderSecond);
            TrickCardPlay thirdPlay = CreatePlay(SeatTwo, HeartOneCardId, PlayOrderThird);
            TrickCardPlay[] trickPlays = { firstPlay, secondPlay, thirdPlay };

            TrickCardPlay leadPlay = LeadCardResolver.GetLeadPlay(trickPlays);

            Assert.That(leadPlay, Is.SameAs(firstPlay));
        }

        [Test]
        public void GetLeadPlay_UnorderedTrickPlays_ReturnsPlayWithLowestPlayOrder()
        {
            TrickCardPlay expectedLead = CreatePlay(SeatTwo, ClubFiveCardId, PlayOrderFirst);
            TrickCardPlay[] trickPlays =
            {
                CreatePlay(SeatZero, DiamondThreeCardId, PlayOrderThird),
                expectedLead,
                CreatePlay(SeatOne, HeartTwoCardId, PlayOrderSecond)
            };

            TrickCardPlay leadPlay = LeadCardResolver.GetLeadPlay(trickPlays);

            Assert.That(leadPlay, Is.SameAs(expectedLead));
        }

        [Test]
        public void GetLeadPlay_TiedMinimumPlayOrders_PreservesFirstEncounteredPlay()
        {
            TrickCardPlay firstMinimumPlay = CreatePlay(SeatOne, DiamondSevenCardId, PlayOrderSecond);
            TrickCardPlay secondMinimumPlay = CreatePlay(SeatTwo, ClubThreeCardId, PlayOrderSecond);
            TrickCardPlay[] trickPlays =
            {
                CreatePlay(SeatZero, DiamondTwoCardId, PlayOrderThird),
                firstMinimumPlay,
                secondMinimumPlay
            };

            TrickCardPlay leadPlay = LeadCardResolver.GetLeadPlay(trickPlays);

            Assert.That(leadPlay, Is.SameAs(firstMinimumPlay));
        }

        private static TrickCardPlay CreatePlay(byte seat, int cardId, byte playOrder)
        {
            return new TrickCardPlay
            {
                Seat = seat,
                Card = DeckRuleSet.GetCardById(cardId),
                PlayOrder = playOrder
            };
        }
    }
}
