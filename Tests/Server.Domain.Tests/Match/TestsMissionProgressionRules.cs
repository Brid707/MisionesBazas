using System;
using System.Collections.Generic;
using Domain;
using NUnit.Framework;

namespace Server.Domain.Tests
{
    [TestFixture]
    public sealed class TestsMissionProgressionRules
    {
        private const int ZeroMission = 0;
        private const int MissionOne = MissionProgressionPolicy.MinimumMissionNumber;
        private const int MissionTwo = 2;
        private const int MissionFive = 5;
        private const int MissionFortyNine = 49;
        private const int MissionFifty = MissionProgressionPolicy.MaximumMissionNumber;
        private const int ExceededTargetMission = 60;

        private const int NegativeAttempt = -1;
        private const int ZeroAttempt = 0;
        private const int InitialAttempt = MissionProgressionPolicy.InitialAttemptNumber;
        private const int SecondAttempt = 2;
        private const int FifthAttempt = 5;
        private const int SixthAttempt = 6;

        private const int TwoPlayers = 2;
        private const int ThreePlayers = LobbyRoomRules.MinimumPlayerLimit;
        private const int FourPlayers = LobbyRoomRules.MaximumPlayerLimit;
        private const int FivePlayers = 5;

        private const byte SeatZero = 0;
        private const byte SeatOne = 1;
        private const byte SeatTwo = 2;
        private const byte SeatThree = 3;

        private const int SingleVoteCount = 1;
        private const int TwoVotesCount = 2;

        [TestCase(MissionOne, MissionFive)]
        [TestCase(MissionFortyNine, MissionFifty)]
        public void CanAdvanceToNextMission_MissionBelowTargetAndMaximum_ReturnsTrue(int currentMissionNumber,
            int targetMissionCount)
        {
            int mission = currentMissionNumber;

            bool canAdvance = MissionProgressionPolicy.CanAdvanceToNextMission(mission, targetMissionCount);

            Assert.That(canAdvance, Is.True);
        }

        [TestCase(ZeroMission, MissionFive)]
        [TestCase(MissionFive, MissionFive)]
        [TestCase(MissionFifty, MissionFifty)]
        [TestCase(MissionFifty, ExceededTargetMission)]
        public void CanAdvanceToNextMission_MissionOutOfRangeOrAtLimit_ReturnsFalse(int currentMissionNumber,
            int targetMissionCount)
        {
            int mission = currentMissionNumber;

            bool canAdvance = MissionProgressionPolicy.CanAdvanceToNextMission(mission, targetMissionCount);

            Assert.That(canAdvance, Is.False);
        }

        [Test]
        public void RegisterVote_NullCurrentVotes_CreatesSingleSeatCollection()
        {
            IReadOnlyCollection<byte> currentVotes = null;

            IReadOnlyCollection<byte> updatedVotes = MissionProgressionPolicy.RegisterVote(currentVotes, SeatOne,
                ThreePlayers);

            Assert.That(updatedVotes, Is.EquivalentTo(new[] { SeatOne }));
        }

        [Test]
        public void RegisterVote_NewVotingSeat_AddsSeatToCollection()
        {
            byte[] currentVotes = { SeatZero };

            IReadOnlyCollection<byte> updatedVotes = MissionProgressionPolicy.RegisterVote(currentVotes, SeatOne,
                ThreePlayers);

            Assert.That(updatedVotes, Is.EquivalentTo(new[] { SeatZero, SeatOne }));
        }

        [Test]
        public void RegisterVote_DuplicateVotingSeat_PreservesUniqueVoteCount()
        {
            byte[] currentVotes = { SeatZero, SeatOne };

            IReadOnlyCollection<byte> updatedVotes = MissionProgressionPolicy.RegisterVote(currentVotes, SeatOne,
                ThreePlayers);

            Assert.That(updatedVotes.Count, Is.EqualTo(TwoVotesCount));
        }

        [Test]
        public void RegisterVote_NewVotingSeat_DoesNotMutateSourceCollection()
        {
            List<byte> currentVotes = new List<byte> { SeatZero };

            MissionProgressionPolicy.RegisterVote(currentVotes, SeatOne, ThreePlayers);

            Assert.That(currentVotes.Count, Is.EqualTo(SingleVoteCount));
        }

        [Test]
        public void IsVoteUnanimous_AllThreeSeatsVoted_ReturnsTrue()
        {
            byte[] votes = { SeatZero, SeatOne, SeatTwo };

            bool isUnanimous = MissionProgressionPolicy.IsVoteUnanimous(votes, ThreePlayers);

            Assert.That(isUnanimous, Is.True);
        }

        [Test]
        public void IsVoteUnanimous_AllFourSeatsVoted_ReturnsTrue()
        {
            byte[] votes = { SeatZero, SeatOne, SeatTwo, SeatThree };

            bool isUnanimous = MissionProgressionPolicy.IsVoteUnanimous(votes, FourPlayers);

            Assert.That(isUnanimous, Is.True);
        }

        [Test]
        public void IsVoteUnanimous_NullVotesCollection_ReturnsFalse()
        {
            IReadOnlyCollection<byte> votes = null;

            bool isUnanimous = MissionProgressionPolicy.IsVoteUnanimous(votes, ThreePlayers);

            Assert.That(isUnanimous, Is.False);
        }

        [TestCase(TwoPlayers)]
        [TestCase(FivePlayers)]
        public void IsVoteUnanimous_UnsupportedPlayerCount_ReturnsFalse(int playerCount)
        {
            byte[] votes = { SeatZero, SeatOne };

            bool isUnanimous = MissionProgressionPolicy.IsVoteUnanimous(votes, playerCount);

            Assert.That(isUnanimous, Is.False);
        }

        [Test]
        public void IsVoteUnanimous_PartialVotes_ReturnsFalse()
        {
            byte[] votes = { SeatZero, SeatOne };

            bool isUnanimous = MissionProgressionPolicy.IsVoteUnanimous(votes, ThreePlayers);

            Assert.That(isUnanimous, Is.False);
        }

        [Test]
        public void IsVoteUnanimous_DuplicateVotesMatchingPlayerCount_ReturnsFalse()
        {
            byte[] votes = { SeatZero, SeatZero, SeatOne };

            bool isUnanimous = MissionProgressionPolicy.IsVoteUnanimous(votes, ThreePlayers);

            Assert.That(isUnanimous, Is.False);
        }

        [Test]
        public void IsVoteUnanimous_SeatOutOfPlayerCountRange_ReturnsFalse()
        {
            byte[] votes = { SeatZero, SeatOne, SeatThree };

            bool isUnanimous = MissionProgressionPolicy.IsVoteUnanimous(votes, ThreePlayers);

            Assert.That(isUnanimous, Is.False);
        }

        [TestCase(ZeroMission, MissionFive, ZeroMission)]
        [TestCase(MissionOne, MissionFive, MissionTwo)]
        [TestCase(MissionFive, MissionFive, MissionFive)]
        [TestCase(MissionFortyNine, MissionFifty, MissionFifty)]
        [TestCase(MissionFifty, MissionFifty, MissionFifty)]
        public void AdvanceToNextMission_ConfiguredMission_RespectsSequentialLimit(int missionNumber,
            int targetMissionCount, int expectedNextMission)
        {
            int currentMission = missionNumber;

            int nextMission = MissionProgressionPolicy.AdvanceToNextMission(currentMission, targetMissionCount);

            Assert.That(nextMission, Is.EqualTo(expectedNextMission));
        }

        [TestCase(InitialAttempt, SecondAttempt)]
        [TestCase(FifthAttempt, SixthAttempt)]
        public void RestartAttempt_ValidAttemptNumber_IncrementsByOne(int currentAttempt, int expectedAttempt)
        {
            int attemptNumber = currentAttempt;

            int nextAttempt = MissionProgressionPolicy.RestartAttempt(attemptNumber);

            Assert.That(nextAttempt, Is.EqualTo(expectedAttempt));
        }

        [TestCase(NegativeAttempt)]
        [TestCase(ZeroAttempt)]
        [TestCase(int.MaxValue)]
        public void RestartAttempt_InvalidCounter_RejectsOverflowOrInvalidAttempt(int attemptNumber)
        {
            int invalidAttempt = attemptNumber;

            TestDelegate restartAttempt = () => MissionProgressionPolicy.RestartAttempt(invalidAttempt);

            Assert.That(restartAttempt, Throws.TypeOf<ArgumentOutOfRangeException>());
        }
    }
}
