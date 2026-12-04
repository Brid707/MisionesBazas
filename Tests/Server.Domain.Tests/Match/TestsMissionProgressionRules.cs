using System;
using Domain;
using NUnit.Framework;

namespace Server.Domain.Tests
{
    [TestFixture]
    public sealed class TestsMissionProgressionRules
    {
        [TestCase(1, 5, 2)]
        [TestCase(5, 5, 5)]
        [TestCase(49, 50, 50)]
        [TestCase(50, 50, 50)]
        public void AdvanceToNextMission_ConfiguredMission_RespectsSequentialLimit(int mission, int target,
            int expected)
        {
            int nextMission = MissionProgressionRules.AdvanceToNextMission(mission, target);

            Assert.That(nextMission, Is.EqualTo(expected));
        }

        [TestCase(0)]
        [TestCase(int.MaxValue)]
        public void RestartAttempt_InvalidCounter_RejectsOverflowOrInvalidAttempt(int attemptNumber)
        {
            TestDelegate restartAttempt = () => MissionProgressionRules.RestartAttempt(attemptNumber);

            Assert.That(restartAttempt, Throws.TypeOf<ArgumentOutOfRangeException>());
        }
    }
}
