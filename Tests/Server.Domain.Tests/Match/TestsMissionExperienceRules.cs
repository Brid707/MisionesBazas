using Domain;
using NUnit.Framework;

namespace Server.Domain.Tests.Match
{
    [TestFixture]
    public sealed class TestsMissionExperienceRules
    {
        private const int MissionOne = MissionProgressionPolicy.MinimumMissionNumber;
        private const int MissionTwo = 2;
        private const int MissionTen = 10;
        private const int MissionFifty = MissionProgressionPolicy.MaximumMissionNumber;

        private const int ExpectedMissionOneBaseXp = MissionExperiencePolicy.BaseMissionXp;
        private const int ExpectedMissionTwoBaseXp = 110;
        private const int ExpectedMissionTenBaseXp = 190;
        private const int ExpectedMissionFiftyBaseXp = 590;

        private const int FirstAttempt = MissionProgressionPolicy.InitialAttemptNumber;
        private const int SecondAttempt = 2;
        private const int FourthAttempt = 4;
        private const int FifthAttempt = 5;
        private const int HundredthAttempt = 100;

        private const int ExpectedMissionOneSecondAttemptXp = 80;
        private const int ExpectedMissionOneFourthAttemptXp = 40;

        private const long ZeroTotalXp = 0;
        private const long OneXpBeforeLevelTwo = 1999;
        private const long ExactLevelTwoXp = MissionExperiencePolicy.XpPerLevel;
        private const long MidLevelThreeXp = 4500;

        private const int LevelOne = 1;
        private const int LevelTwo = 2;
        private const int LevelThree = 3;
        private const long RemainingOneXp = 1;
        private const long MidLevelThreeProgressXp = 500;
        private const long MidLevelThreeRemainingXp = 1500;

        [TestCase(MissionOne, ExpectedMissionOneBaseXp)]
        [TestCase(MissionTwo, ExpectedMissionTwoBaseXp)]
        [TestCase(MissionTen, ExpectedMissionTenBaseXp)]
        [TestCase(MissionFifty, ExpectedMissionFiftyBaseXp)]
        public void CalculateBaseMissionXp_ValidMissionNumber_ReturnsExpectedBaseXp(int missionNumber,
            int expectedBaseXp)
        {
            int evaluatedMission = missionNumber;

            int baseXp = MissionExperiencePolicy.CalculateBaseMissionXp(evaluatedMission);

            Assert.That(baseXp, Is.EqualTo(expectedBaseXp));
        }

        [TestCase(MissionOne, FirstAttempt, ExpectedMissionOneBaseXp)]
        [TestCase(MissionFifty, FirstAttempt, ExpectedMissionFiftyBaseXp)]
        [TestCase(MissionOne, SecondAttempt, ExpectedMissionOneSecondAttemptXp)]
        [TestCase(MissionOne, FourthAttempt, ExpectedMissionOneFourthAttemptXp)]
        public void CalculateMissionXp_WithinPenaltyRange_AppliesAttemptPenalty(int missionNumber,
            int attemptNumber, int expectedXp)
        {
            int evaluatedMission = missionNumber;

            int awardedXp = MissionExperiencePolicy.CalculateMissionXp(evaluatedMission, attemptNumber);

            Assert.That(awardedXp, Is.EqualTo(expectedXp));
        }

        [TestCase(MissionOne, FifthAttempt)]
        [TestCase(MissionOne, HundredthAttempt)]
        [TestCase(MissionFifty, int.MaxValue)]
        public void CalculateMissionXp_ExcessiveAttempts_ClampsToMinimumMissionXp(int missionNumber,
            int attemptNumber)
        {
            int evaluatedMission = missionNumber;

            int awardedXp = MissionExperiencePolicy.CalculateMissionXp(evaluatedMission, attemptNumber);

            Assert.That(awardedXp, Is.EqualTo(MissionExperiencePolicy.MinimumMissionXp));
        }

        [TestCase(ZeroTotalXp, LevelOne)]
        [TestCase(OneXpBeforeLevelTwo, LevelOne)]
        [TestCase(ExactLevelTwoXp, LevelTwo)]
        [TestCase(MidLevelThreeXp, LevelThree)]
        [TestCase(long.MaxValue, int.MaxValue)]
        public void CalculateLevelProgress_TotalXp_ComputesExpectedLevel(long totalXp, int expectedLevel)
        {
            long accumulatedXp = totalXp;

            PlayerLevelProgress progress = MissionExperiencePolicy.CalculateLevelProgress(accumulatedXp);

            Assert.That(progress.Level, Is.EqualTo(expectedLevel));
        }

        [TestCase(ZeroTotalXp, ZeroTotalXp)]
        [TestCase(OneXpBeforeLevelTwo, OneXpBeforeLevelTwo)]
        [TestCase(ExactLevelTwoXp, ZeroTotalXp)]
        [TestCase(MidLevelThreeXp, MidLevelThreeProgressXp)]
        public void CalculateLevelProgress_TotalXp_ComputesExpectedXpInLevel(long totalXp, long expectedXpInLevel)
        {
            long accumulatedXp = totalXp;

            PlayerLevelProgress progress = MissionExperiencePolicy.CalculateLevelProgress(accumulatedXp);

            Assert.That(progress.XpInLevel, Is.EqualTo(expectedXpInLevel));
        }

        [TestCase(ZeroTotalXp, ExactLevelTwoXp)]
        [TestCase(OneXpBeforeLevelTwo, RemainingOneXp)]
        [TestCase(ExactLevelTwoXp, ExactLevelTwoXp)]
        [TestCase(MidLevelThreeXp, MidLevelThreeRemainingXp)]
        public void CalculateLevelProgress_TotalXp_ComputesExpectedRemainingXp(long totalXp, long expectedRemainingXp)
        {
            long accumulatedXp = totalXp;

            PlayerLevelProgress progress = MissionExperiencePolicy.CalculateLevelProgress(accumulatedXp);

            Assert.That(progress.RemainingXp, Is.EqualTo(expectedRemainingXp));
        }

        [Test]
        public void CalculateLevelProgress_TotalXp_PreservesOriginalTotalXp()
        {
            long accumulatedXp = MidLevelThreeXp;

            PlayerLevelProgress progress = MissionExperiencePolicy.CalculateLevelProgress(accumulatedXp);

            Assert.That(progress.TotalXp, Is.EqualTo(MidLevelThreeXp));
        }
    }
}
