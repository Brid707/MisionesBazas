using System;

using NUnit.Framework;
using TrickTakingMissions.Rules.Models;
using TrickTakingMissions.Rules.Rules;

namespace Shared.Rules.Tests.Rules
{
    [TestFixture]
    public sealed class TestsLeadCardResolver
    {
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
            TrickCardPlay expectedPlay = CreatePlay(1, 5, 0);
            TrickCardPlay[] trickPlays = { expectedPlay };

            TrickCardPlay leadPlay = LeadCardResolver.GetLeadPlay(trickPlays);

            Assert.That(leadPlay, Is.SameAs(expectedPlay));
        }

        [Test]
        public void GetLeadPlay_AscendingPlayOrders_ReturnsLowestPlayOrder()
        {
            TrickCardPlay firstPlay = CreatePlay(0, 1, 0);
            TrickCardPlay secondPlay = CreatePlay(1, 10, 1);
            TrickCardPlay thirdPlay = CreatePlay(2, 19, 2);
            TrickCardPlay[] trickPlays = { firstPlay, secondPlay, thirdPlay };

            TrickCardPlay leadPlay = LeadCardResolver.GetLeadPlay(trickPlays);

            Assert.That(leadPlay, Is.SameAs(firstPlay));
        }

        [Test]
        public void GetLeadPlay_UnorderedTrickPlays_ReturnsPlayWithLowestPlayOrder()
        {
            TrickCardPlay expectedLead = CreatePlay(2, 14, 0);
            TrickCardPlay[] trickPlays =
            {
                CreatePlay(0, 3, 2),
                expectedLead,
                CreatePlay(1, 20, 1)
            };

            TrickCardPlay leadPlay = LeadCardResolver.GetLeadPlay(trickPlays);

            Assert.That(leadPlay, Is.SameAs(expectedLead));
        }

        [Test]
        public void GetLeadPlay_TiedMinimumPlayOrders_PreservesFirstEncounteredPlay()
        {
            TrickCardPlay firstMinimumPlay = CreatePlay(1, 7, 1);
            TrickCardPlay secondMinimumPlay = CreatePlay(2, 12, 1);
            TrickCardPlay[] trickPlays =
            {
                CreatePlay(0, 2, 2),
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
                Card = DeckRules.GetCardById(cardId),
                PlayOrder = playOrder
            };
        }
    }
}
