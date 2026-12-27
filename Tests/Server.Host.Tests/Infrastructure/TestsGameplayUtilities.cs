using System;
using System.Collections.Generic;
using System.Linq;
using Domain;
using Infrastructure.Gameplay;
using NUnit.Framework;
using TrickTakingMissions.Rules.Enums;
using TrickTakingMissions.Rules.Models;
using TrickTakingMissions.Rules.Rules;

namespace Server.Host.Tests.Infrastructure
{
    [TestFixture]
    public sealed class TestsGameplayUtilities
    {
        private const int ThreePlayers = 3;
        private const int FourPlayers = 4;
        private const int InvalidParticipantCount = 2;
        private const int ZeroIndex = 0;
        private const int ZeroCount = 0;
        private const int NoHostUserId = 0;
        private const int FirstUserId = 101;
        private const int SecondUserId = 102;
        private const int ThirdUserId = 103;
        private const int MissionWithThreeObjectives = 4;
        private const int MissionWithZeroObjectives = 5;
        private const int ExpectedThreeObjectivesCount = 3;
        private const long ZeroMilliseconds = 0L;

        [Test]
        public void CreateMissionDeal_ThreePlayers_DealsAllFortyUniqueCards()
        {
            SecureMissionDeckDealer dealer = new SecureMissionDeckDealer();

            MissionDeal deal = dealer.CreateMissionDeal(ThreePlayers);

            Assert.That(deal.HandsBySeat.Count == ThreePlayers &&
                deal.HandsBySeat.SelectMany(hand => hand).Select(card => card.IdCard).Distinct().Count() ==
                DeckRuleSet.TotalDeckSize, Is.True);
        }

        [Test]
        public void CreateMissionDeal_FourPlayers_DealsAllFortyUniqueCardsWithValidCaptainSeat()
        {
            SecureMissionDeckDealer dealer = new SecureMissionDeckDealer();

            MissionDeal deal = dealer.CreateMissionDeal(FourPlayers);

            Assert.That(deal.HandsBySeat.Count == FourPlayers &&
                deal.CaptainSeat >= ZeroIndex && deal.CaptainSeat < FourPlayers &&
                deal.HandsBySeat.SelectMany(hand => hand).Select(card => card.IdCard).Distinct().Count() ==
                DeckRuleSet.TotalDeckSize, Is.True);
        }

        [Test]
        public void CreateMissionDeal_UnsupportedParticipantCount_ThrowsArgumentOutOfRangeException()
        {
            SecureMissionDeckDealer dealer = new SecureMissionDeckDealer();

            TestDelegate dealCards = () => dealer.CreateMissionDeal(InvalidParticipantCount);

            Assert.That(dealCards, Throws.TypeOf<ArgumentOutOfRangeException>());
        }

        [Test]
        public void CreateMissionObjectives_MissionWithObjectives_CreatesExpectedNonSpecialObjectives()
        {
            SecureMissionDeckDealer dealer = new SecureMissionDeckDealer();
            MissionDefinition definition = MissionCatalog.GetMission(MissionWithThreeObjectives);

            IReadOnlyList<MissionObjective> objectives = dealer.CreateMissionObjectives(definition);

            Assert.That(objectives.Count == ExpectedThreeObjectivesCount &&
                objectives.All(objective => DeckRuleSet.GetCardById(objective.CardId).Suit != CardSuit.Special),
                Is.True);
        }

        [Test]
        public void CreateMissionObjectives_MissionWithZeroObjectives_ReturnsEmptyCollection()
        {
            SecureMissionDeckDealer dealer = new SecureMissionDeckDealer();
            MissionDefinition definition = MissionCatalog.GetMission(MissionWithZeroObjectives);

            IReadOnlyList<MissionObjective> objectives = dealer.CreateMissionObjectives(definition);

            Assert.That(objectives.Count, Is.EqualTo(ZeroCount));
        }

        [Test]
        public void SelectHostUserId_EmptyParticipantList_ReturnsZero()
        {
            LobbyHostSelection hostSelection = new LobbyHostSelection();

            int selectedHostUserId = hostSelection.SelectHostUserId(Array.Empty<int>());

            Assert.That(selectedHostUserId, Is.EqualTo(NoHostUserId));
        }

        [Test]
        public void SelectHostUserId_SingleParticipant_ReturnsOnlyParticipant()
        {
            LobbyHostSelection hostSelection = new LobbyHostSelection();

            int selectedHostUserId = hostSelection.SelectHostUserId(new[] { FirstUserId });

            Assert.That(selectedHostUserId, Is.EqualTo(FirstUserId));
        }

        [Test]
        public void SelectHostUserId_MultipleParticipants_ReturnsMemberOfEligibleList()
        {
            LobbyHostSelection hostSelection = new LobbyHostSelection();
            int[] eligibleParticipants = new[] { FirstUserId, SecondUserId, ThirdUserId };

            int selectedHostUserId = hostSelection.SelectHostUserId(eligibleParticipants);

            Assert.That(eligibleParticipants.Contains(selectedHostUserId), Is.True);
        }

        [Test]
        public void GenerateCode_DefaultInvocation_ProducesValidNormalizedLobbyCode()
        {
            RandomLobbyCodeGenerator generator = new RandomLobbyCodeGenerator();

            string generatedCode = generator.GenerateCode();

            Assert.That(LobbyCodeRules.IsCodeFormatValid(generatedCode) &&
                LobbyCodeRules.NormalizeCode(generatedCode) == generatedCode, Is.True);
        }

        [Test]
        public void NewGuid_ConsecutiveCalls_ReturnsNonEmptyDistinctIdentifiers()
        {
            GuidIdentifierGenerator generator = new GuidIdentifierGenerator();
            Guid firstIdentifier = generator.GenerateGuid();

            Guid secondIdentifier = generator.GenerateGuid();

            Assert.That(firstIdentifier != Guid.Empty && secondIdentifier != Guid.Empty &&
                firstIdentifier != secondIdentifier, Is.True);
        }

        [Test]
        public void GetTimestampMilliseconds_ConsecutiveCalls_ReturnsNonNegativeMonotonicTimestamps()
        {
            MonotonicMatchClock clock = new MonotonicMatchClock();
            long firstTimestamp = clock.GetTimestampMilliseconds();

            long secondTimestamp = clock.GetTimestampMilliseconds();

            Assert.That(firstTimestamp >= ZeroMilliseconds && secondTimestamp >= firstTimestamp, Is.True);
        }

        [Test]
        public void UtcNow_DefaultInvocation_ReturnsUtcDateTimeKind()
        {
            SystemClock clock = new SystemClock();

            DateTime currentUtc = clock.UtcNow;

            Assert.That(currentUtc.Kind, Is.EqualTo(DateTimeKind.Utc));
        }
    }
}
