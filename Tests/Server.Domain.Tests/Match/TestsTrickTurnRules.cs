using System.Collections.Generic;
using Domain;
using NUnit.Framework;
using TrickTakingMissions.Rules.Models;
using TrickTakingMissions.Rules.Rules;

namespace Server.Domain.Tests.Match
{
    [TestFixture]
    public sealed class TestsTrickTurnRules
    {
        private const int ThreePlayers = LobbyRoomRules.MinimumPlayerLimit;
        private const int FourPlayers = LobbyRoomRules.MaximumPlayerLimit;
        private const int TwoPlaysCount = 2;

        private const byte SeatZero = 0;
        private const byte SeatOne = 1;
        private const byte SeatTwo = 2;
        private const byte SeatThree = 3;

        private const byte FirstPlayOrder = 0;
        private const byte SecondPlayOrder = 1;
        private const byte ThirdPlayOrder = 2;

        private const int DiamondFourCardId = 4;
        private const int DiamondEightCardId = 8;
        private const int ClubNineCardId = 18;
        private const int SpecialHeartCardId = 38;

        [TestCase(SeatZero, ThreePlayers, SeatOne)]
        [TestCase(SeatOne, ThreePlayers, SeatTwo)]
        [TestCase(SeatTwo, ThreePlayers, SeatZero)]
        [TestCase(SeatZero, FourPlayers, SeatOne)]
        [TestCase(SeatOne, FourPlayers, SeatTwo)]
        [TestCase(SeatTwo, FourPlayers, SeatThree)]
        [TestCase(SeatThree, FourPlayers, SeatZero)]
        public void GetNextClockwiseSeat_ValidSeatAndPlayerCount_WrapsClockwise(
            byte currentSeat,
            int playerCount,
            byte expectedNextSeat)
        {
            byte startingSeat = currentSeat;

            byte nextSeat = ParticipantSeatRuleSet.GetNextClockwiseSeat(startingSeat, playerCount);

            Assert.That(nextSeat, Is.EqualTo(expectedNextSeat));
        }

        [TestCase(SeatZero, ThreePlayers, SeatOne)]
        [TestCase(SeatTwo, ThreePlayers, SeatZero)]
        [TestCase(SeatThree, FourPlayers, SeatZero)]
        public void GetNextTurnSeat_ValidSeatAndPlayerCount_RotatesClockwise(
            byte currentSeat,
            int playerCount,
            byte expectedNextSeat)
        {
            byte startingSeat = currentSeat;

            byte nextSeat = TrickTurnRuleSet.GetNextTurnSeat(startingSeat, playerCount);

            Assert.That(nextSeat, Is.EqualTo(expectedNextSeat));
        }

        [Test]
        public void IsTrickComplete_NullTrickPlays_ReturnsFalse()
        {
            IReadOnlyList<TrickCardPlay> trickPlays = null;

            bool isComplete = TrickTurnRuleSet.IsTrickComplete(trickPlays, ThreePlayers);

            Assert.That(isComplete, Is.False);
        }

        [Test]
        public void IsTrickComplete_FewerPlaysThanPlayerCount_ReturnsFalse()
        {
            TrickCardPlay[] trickPlays = CreateSequentialPlays(TwoPlaysCount);

            bool isComplete = TrickTurnRuleSet.IsTrickComplete(trickPlays, ThreePlayers);

            Assert.That(isComplete, Is.False);
        }

        [TestCase(ThreePlayers)]
        [TestCase(FourPlayers)]
        public void IsTrickComplete_ExactPlayerCountPlays_ReturnsTrue(int playerCount)
        {
            TrickCardPlay[] trickPlays = CreateSequentialPlays(playerCount);

            bool isComplete = TrickTurnRuleSet.IsTrickComplete(trickPlays, playerCount);

            Assert.That(isComplete, Is.True);
        }

        [Test]
        public void IsTrickComplete_MorePlaysThanPlayerCount_ReturnsFalse()
        {
            TrickCardPlay[] trickPlays = CreateSequentialPlays(FourPlayers);

            bool isComplete = TrickTurnRuleSet.IsTrickComplete(trickPlays, ThreePlayers);

            Assert.That(isComplete, Is.False);
        }

        [Test]
        public void GetNextTrickLeaderSeat_NormalCardWinsTrick_ReturnsWinningSeat()
        {
            TrickCardPlay[] trickPlays =
            {
                CreatePlay(SeatZero, DiamondFourCardId, FirstPlayOrder),
                CreatePlay(SeatOne, DiamondEightCardId, SecondPlayOrder),
                CreatePlay(SeatTwo, ClubNineCardId, ThirdPlayOrder)
            };

            byte nextLeaderSeat = TrickTurnRuleSet.GetNextTrickLeaderSeat(trickPlays, ThreePlayers);

            Assert.That(nextLeaderSeat, Is.EqualTo(SeatOne));
        }

        [Test]
        public void GetNextTrickLeaderSeat_SpecialCardWinsTrick_ReturnsSpecialCardSeat()
        {
            TrickCardPlay[] trickPlays =
            {
                CreatePlay(SeatZero, DiamondEightCardId, FirstPlayOrder),
                CreatePlay(SeatOne, ClubNineCardId, SecondPlayOrder),
                CreatePlay(SeatTwo, SpecialHeartCardId, ThirdPlayOrder)
            };

            byte nextLeaderSeat = TrickTurnRuleSet.GetNextTrickLeaderSeat(trickPlays, ThreePlayers);

            Assert.That(nextLeaderSeat, Is.EqualTo(SeatTwo));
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

        private static TrickCardPlay[] CreateSequentialPlays(int playCount)
        {
            TrickCardPlay[] plays = new TrickCardPlay[playCount];
            for (int index = FirstPlayOrder; index < playCount; index++)
            {
                plays[index] = CreatePlay((byte)index, DeckRuleSet.MinimumCardId + index, (byte)index);
            }

            return plays;
        }
    }
}
