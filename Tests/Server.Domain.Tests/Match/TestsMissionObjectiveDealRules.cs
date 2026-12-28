using System;
using System.Collections.Generic;
using System.Linq;
using Domain;
using NUnit.Framework;
using TrickTakingMissions.Rules.Enums;
using TrickTakingMissions.Rules.Models;

namespace Server.Domain.Tests
{
    [TestFixture]
    public sealed class TestsMissionObjectiveDealRules
    {
        private const int NormalCardCount = 36;
        private const int MinimumNormalCardId = 1;
        private const int ReproducibleTestSeed = 173;

        private static IEnumerable<int> AllMissionNumbers => Enumerable.Range(MissionCatalog.MinimumMissionNumber,
            MissionCatalog.MaximumMissionNumber);

        [TestCaseSource(nameof(AllMissionNumbers))]
        public void DrawObjectives_AllFiftyDefinitions_PreservesMissionNumber(int missionNumber)
        {
            MissionDefinition definition = MissionCatalog.GetMission(missionNumber);

            MissionObjectiveDealRuleSet.DrawObjectives(definition, new Random(ReproducibleTestSeed));

            Assert.That(definition.MissionNumber, Is.EqualTo(missionNumber));
        }

        [TestCaseSource(nameof(AllMissionNumbers))]
        public void DrawObjectives_AllFiftyDefinitions_DrawsConfiguredObjectiveCount(int missionNumber)
        {
            MissionDefinition definition = MissionCatalog.GetMission(missionNumber);

            IReadOnlyList<MissionObjective> objectives = MissionObjectiveDealRuleSet.DrawObjectives(definition,
                new Random(ReproducibleTestSeed));

            Assert.That(objectives.Count, Is.EqualTo(definition.ObjectiveCardCount));
        }

        [TestCaseSource(nameof(AllMissionNumbers))]
        public void DrawObjectives_AllFiftyDefinitions_DrawsDistinctObjectives(int missionNumber)
        {
            MissionDefinition definition = MissionCatalog.GetMission(missionNumber);

            IReadOnlyList<MissionObjective> objectives = MissionObjectiveDealRuleSet.DrawObjectives(definition,
                new Random(ReproducibleTestSeed));

            Assert.That(objectives.Select(objective => objective.CardId).Distinct().Count(),
                Is.EqualTo(objectives.Count));
        }

        [TestCaseSource(nameof(AllMissionNumbers))]
        public void DrawObjectives_AllFiftyDefinitions_ExcludesSpecialCards(int missionNumber)
        {
            MissionDefinition definition = MissionCatalog.GetMission(missionNumber);

            IReadOnlyList<MissionObjective> objectives = MissionObjectiveDealRuleSet.DrawObjectives(definition,
                new Random(ReproducibleTestSeed));

            Assert.That(objectives.All(objective => objective.CardId >= MinimumNormalCardId &&
                objective.CardId <= NormalCardCount), Is.True);
        }

        [TestCaseSource(nameof(AllMissionNumbers))]
        public void DrawObjectives_AllFiftyDefinitions_StartsWithUnassignedPendingObjectives(int missionNumber)
        {
            MissionDefinition definition = MissionCatalog.GetMission(missionNumber);

            IReadOnlyList<MissionObjective> objectives = MissionObjectiveDealRuleSet.DrawObjectives(definition,
                new Random(ReproducibleTestSeed));

            Assert.That(objectives.All(objective => objective.AssignedSeat == null
                && objective.Status == ObjectiveStatus.Pending && objective.CompletedAtTrickNumber == null), Is.True);
        }

        [TestCaseSource(nameof(AllMissionNumbers))]
        public void DrawObjectives_AllFiftyDefinitions_AssignsConfiguredTokens(int missionNumber)
        {
            MissionDefinition definition = MissionCatalog.GetMission(missionNumber);

            IReadOnlyList<MissionObjective> objectives = MissionObjectiveDealRuleSet.DrawObjectives(definition,
                new Random(ReproducibleTestSeed));

            Assert.That(objectives.Take(definition.Tokens.Count).Select(objective => objective.Token),
                Is.EqualTo(definition.Tokens));
        }

        [Test]
        public void CreateObjectives_DuplicateNormalCard_RejectsMalformedObjectiveDeck()
        {
            int[] duplicatedIds = Enumerable.Repeat(MinimumNormalCardId, NormalCardCount).ToArray();

            TestDelegate createObjectives = () => MissionObjectiveDealRuleSet.CreateObjectives(
                MissionCatalog.GetMission(MissionCatalog.MinimumMissionNumber), duplicatedIds);

            Assert.That(createObjectives, Throws.TypeOf<ArgumentException>());
        }
    }
}
