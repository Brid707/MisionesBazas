using Domain;
using NUnit.Framework;
using TrickTakingMissions.Rules.Models;
using TrickTakingMissions.Rules.Rules;

namespace Server.Domain.Tests.Match
{
    [TestFixture]
    public sealed class TestsTrickWinnerRules
    {
        private const byte SeatZero = 0;
        private const byte SeatOne = 1;
        private const byte SeatTwo = 2;
        private const byte SeatThree = 3;

        private const byte FirstPlayOrder = 0;
        private const byte SecondPlayOrder = 1;
        private const byte ThirdPlayOrder = 2;
        private const byte FourthPlayOrder = 3;

        private const int DiamondThreeCardId = 3;
        private const int DiamondSevenCardId = 7;
        private const int DiamondNineCardId = 9;
        private const int ClubNineCardId = 18;
        private const int HeartEightCardId = 26;
        private const int SpecialSpadeCardId = 37;
        private const int SpecialHeartCardId = 38;
        private const int SpecialClubCardId = 39;
        private const int SpecialDiamondCardId = 40;

        [Test]
        public void DetermineTrickWinner_AllNormalCardsInLeadSuit_ReturnsHighestNumberPlay()
        {
            TrickCardPlay expectedWinner = CreatePlay(SeatOne, DiamondNineCardId, SecondPlayOrder);
            TrickCardPlay[] trickPlays =
            {
                CreatePlay(SeatZero, DiamondThreeCardId, FirstPlayOrder),
                expectedWinner,
                CreatePlay(SeatTwo, DiamondSevenCardId, ThirdPlayOrder)
            };

            TrickCardPlay winningPlay = TrickWinnerResolver.DetermineTrickWinner(trickPlays);

            Assert.That(winningPlay, Is.SameAs(expectedWinner));
        }

        [Test]
        public void DetermineTrickWinner_HigherOffSuitNormalCard_KeepsLeadSuitWinner()
        {
            TrickCardPlay expectedWinner = CreatePlay(SeatZero, DiamondThreeCardId, FirstPlayOrder);
            TrickCardPlay[] trickPlays =
            {
                expectedWinner,
                CreatePlay(SeatOne, ClubNineCardId, SecondPlayOrder),
                CreatePlay(SeatTwo, HeartEightCardId, ThirdPlayOrder)
            };

            TrickCardPlay winningPlay = TrickWinnerResolver.DetermineTrickWinner(trickPlays);

            Assert.That(winningPlay, Is.SameAs(expectedWinner));
        }

        [Test]
        public void DetermineTrickWinner_SpecialCardAgainstHighestNormalLead_ReturnsSpecialCardPlay()
        {
            TrickCardPlay expectedWinner = CreatePlay(SeatTwo, SpecialDiamondCardId, ThirdPlayOrder);
            TrickCardPlay[] trickPlays =
            {
                CreatePlay(SeatZero, DiamondNineCardId, FirstPlayOrder),
                CreatePlay(SeatOne, ClubNineCardId, SecondPlayOrder),
                expectedWinner
            };

            TrickCardPlay winningPlay = TrickWinnerResolver.DetermineTrickWinner(trickPlays);

            Assert.That(winningPlay, Is.SameAs(expectedWinner));
        }

        [Test]
        public void DetermineTrickWinner_MultipleSpecialCards_ReturnsHighestSpecialSymbolPlay()
        {
            TrickCardPlay expectedWinner = CreatePlay(SeatTwo, SpecialSpadeCardId, ThirdPlayOrder);
            TrickCardPlay[] trickPlays =
            {
                CreatePlay(SeatZero, SpecialDiamondCardId, FirstPlayOrder),
                CreatePlay(SeatOne, SpecialHeartCardId, SecondPlayOrder),
                expectedWinner,
                CreatePlay(SeatThree, SpecialClubCardId, FourthPlayOrder)
            };

            TrickCardPlay winningPlay = TrickWinnerResolver.DetermineTrickWinner(trickPlays);

            Assert.That(winningPlay, Is.SameAs(expectedWinner));
        }

        [Test]
        public void DetermineTrickWinner_SpecialLeadAgainstNormalCards_KeepsSpecialLeadWinner()
        {
            TrickCardPlay expectedWinner = CreatePlay(SeatZero, SpecialClubCardId, FirstPlayOrder);
            TrickCardPlay[] trickPlays =
            {
                expectedWinner,
                CreatePlay(SeatOne, DiamondNineCardId, SecondPlayOrder),
                CreatePlay(SeatTwo, ClubNineCardId, ThirdPlayOrder)
            };

            TrickCardPlay winningPlay = TrickWinnerResolver.DetermineTrickWinner(trickPlays);

            Assert.That(winningPlay, Is.SameAs(expectedWinner));
        }

        [Test]
        public void DetermineTrickWinner_UnorderedTrickPlays_DeterminesLeadSuitByLowestPlayOrder()
        {
            TrickCardPlay expectedWinner = CreatePlay(SeatTwo, DiamondSevenCardId, ThirdPlayOrder);
            TrickCardPlay[] trickPlays =
            {
                CreatePlay(SeatOne, ClubNineCardId, SecondPlayOrder),
                expectedWinner,
                CreatePlay(SeatZero, DiamondThreeCardId, FirstPlayOrder)
            };

            TrickCardPlay winningPlay = TrickWinnerResolver.DetermineTrickWinner(trickPlays);

            Assert.That(winningPlay, Is.SameAs(expectedWinner));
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
