using System.Collections.Generic;
using System.Linq;

using Domain;
using NUnit.Framework;
using TrickTakingMissions.Rules.Enums;

namespace Server.Domain.Tests.Match
{
    [TestFixture]
    public sealed class TestsMissionCatalog
    {
        private const int NegativeMissionNumber = -1;
        private const int ZeroMissionNumber = 0;
        private const int AboveMaximumMissionNumber = 51;

        private const int Mission01 = 1;
        private const int Mission05 = 5;
        private const int Mission06 = 6;
        private const int Mission11 = 11;
        private const int Mission18 = 18;
        private const int Mission19 = 19;
        private const int Mission29 = 29;
        private const int Mission48 = 48;
        private const int Mission50 = 50;

        [Test]
        public void GetAllMissions_OfficialCatalog_ContainsFiftyMissions()
        {
            int expectedCount = MissionCatalog.MaximumMissionNumber;

            IReadOnlyList<MissionDefinition> missions = MissionCatalog.GetAllMissions();

            Assert.That(missions.Count, Is.EqualTo(expectedCount));
        }

        [Test]
        public void GetAllMissions_OfficialCatalog_OrdersMissionsSequentiallyFromOneToFifty()
        {
            IEnumerable<int> expectedNumbers = Enumerable.Range(MissionCatalog.MinimumMissionNumber,
                MissionCatalog.MaximumMissionNumber);

            IReadOnlyList<MissionDefinition> missions = MissionCatalog.GetAllMissions();

            Assert.That(missions.Select(mission => mission.MissionNumber), Is.EqualTo(expectedNumbers));
        }

        [Test]
        public void GetAllMissions_OfficialCatalog_AssignsNonEmptyDescriptions()
        {
            IReadOnlyList<MissionDefinition> missions = MissionCatalog.GetAllMissions();

            bool hasAllDescriptions = missions.All(mission => !string.IsNullOrWhiteSpace(mission.Description));

            Assert.That(hasAllDescriptions, Is.True);
        }

        [Test]
        public void GetAllMissions_OfficialCatalog_KeepsTokenCountWithinObjectiveCardCount()
        {
            IReadOnlyList<MissionDefinition> missions = MissionCatalog.GetAllMissions();

            bool areTokenCountsValid = missions.All(mission => mission.Tokens.Count <= mission.ObjectiveCardCount);

            Assert.That(areTokenCountsValid, Is.True);
        }

        [Test]
        public void GetAllMissions_CalledTwice_ReturnsSameImmutableInstance()
        {
            IReadOnlyList<MissionDefinition> firstCatalog = MissionCatalog.GetAllMissions();

            IReadOnlyList<MissionDefinition> secondCatalog = MissionCatalog.GetAllMissions();

            Assert.That(secondCatalog, Is.SameAs(firstCatalog));
        }

        [TestCase(Mission01, SpecialMissionRuleType.None)]
        [TestCase(Mission05, SpecialMissionRuleType.M05_OnePlayerWinsNoTricks)]
        [TestCase(Mission11, SpecialMissionRuleType.M11_CaptainSilencesOnePlayer)]
        [TestCase(Mission29, SpecialMissionRuleType.M29_MaxTrickDifferenceTwo)]
        [TestCase(Mission48, SpecialMissionRuleType.M48_OmegaObjectiveCompletedInLastTrick)]
        [TestCase(Mission50, SpecialMissionRuleType.M50_SplitTrickWinsDistribution)]
        public void GetMission_ConfiguredMission_ReturnsExpectedSpecialRule(int missionNumber,
            SpecialMissionRuleType expectedRule)
        {
            int requestedMission = missionNumber;

            MissionDefinition definition = MissionCatalog.GetMission(requestedMission);

            Assert.That(definition.SpecialRule, Is.EqualTo(expectedRule));
        }

        [TestCase(Mission01, CommunicationRuleType.Standard)]
        [TestCase(Mission06, CommunicationRuleType.Interference)]
        [TestCase(Mission18, CommunicationRuleType.DisruptionUntilTrick2)]
        [TestCase(Mission19, CommunicationRuleType.DisruptionUntilTrick3)]
        [TestCase(Mission29, CommunicationRuleType.Interference)]
        public void GetMission_ConfiguredMission_ReturnsExpectedCommunicationRule(int missionNumber,
            CommunicationRuleType expectedRule)
        {
            int requestedMission = missionNumber;

            MissionDefinition definition = MissionCatalog.GetMission(requestedMission);

            Assert.That(definition.CommunicationRule, Is.EqualTo(expectedRule));
        }

        [TestCase(NegativeMissionNumber)]
        [TestCase(ZeroMissionNumber)]
        [TestCase(AboveMaximumMissionNumber)]
        public void GetMission_OutOfCatalogRange_ThrowsKeyNotFoundException(int invalidMissionNumber)
        {
            int requestedMission = invalidMissionNumber;

            TestDelegate getMission = () => MissionCatalog.GetMission(requestedMission);

            Assert.That(getMission, Throws.TypeOf<KeyNotFoundException>());
        }
    }
}
