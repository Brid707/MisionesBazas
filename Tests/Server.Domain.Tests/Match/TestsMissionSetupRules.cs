using System.Collections.Generic;
using System.Linq;
using Domain;
using NUnit.Framework;

namespace Server.Domain.Tests.Match
{
    [TestFixture]
    public sealed class TestsMissionSetupRules
    {
        private const int ZeroPlayers = 0;
        private const int TwoPlayers = 2;
        private const int ThreePlayers = LobbyRoomRules.MinimumPlayerLimit;
        private const int FourPlayers = LobbyRoomRules.MaximumPlayerLimit;
        private const int FivePlayers = 5;

        private const byte SeatZero = 0;
        private const byte SeatOne = 1;
        private const byte SeatTwo = 2;
        private const byte SeatThree = 3;
        private const byte OutOfBoundsSeat = 4;

        private const int FirstObjectiveIndex = 0;
        private const int SecondObjectiveIndex = 1;
        private const int NegativeObjectiveIndex = -1;
        private const int OutOfBoundsObjectiveIndex = 2;

        private const int FirstObjectiveCardId = 1;
        private const int SecondObjectiveCardId = 10;

        private const int ZeroConsecutivePasses = 0;
        private const int OneConsecutivePass = 1;
        private const int TwoConsecutivePasses = 2;

        [Test]
        public void CanDraftObjective_ValidStandardDraftTurn_ReturnsTrue()
        {
            MissionDraftContext context = CreateDraftContext();

            bool canDraft = MissionSetupRuleSet.CanDraftObjective(context);

            Assert.That(canDraft, Is.True);
        }

        [Test]
        public void CanDraftObjective_NullContext_ReturnsFalse()
        {
            MissionDraftContext context = null;

            bool canDraft = MissionSetupRuleSet.CanDraftObjective(context);

            Assert.That(canDraft, Is.False);
        }

        [Test]
        public void CanDraftObjective_NullDefinition_ReturnsFalse()
        {
            MissionDraftContext context = CreateDraftContext() with { Definition = null };

            bool canDraft = MissionSetupRuleSet.CanDraftObjective(context);

            Assert.That(canDraft, Is.False);
        }

        [Test]
        public void CanDraftObjective_NullCurrentObjectives_ReturnsFalse()
        {
            MissionDraftContext context = CreateDraftContext() with { CurrentObjectives = null };

            bool canDraft = MissionSetupRuleSet.CanDraftObjective(context);

            Assert.That(canDraft, Is.False);
        }

        [TestCase(TwoPlayers)]
        [TestCase(FivePlayers)]
        public void CanDraftObjective_UnsupportedPlayerCount_ReturnsFalse(int playerCount)
        {
            MissionDraftContext context = CreateDraftContext() with { PlayerCount = playerCount };

            bool canDraft = MissionSetupRuleSet.CanDraftObjective(context);

            Assert.That(canDraft, Is.False);
        }

        [TestCase(NegativeObjectiveIndex)]
        [TestCase(OutOfBoundsObjectiveIndex)]
        public void CanDraftObjective_ObjectiveIndexOutOfRange_ReturnsFalse(int objectiveIndex)
        {
            MissionDraftContext context = CreateDraftContext() with { ObjectiveIndex = objectiveIndex };

            bool canDraft = MissionSetupRuleSet.CanDraftObjective(context);

            Assert.That(canDraft, Is.False);
        }

        [Test]
        public void CanDraftObjective_AttemptingSeatOutOfRange_ReturnsFalse()
        {
            MissionDraftContext context = CreateDraftContext(attemptingSeat: ThreePlayers);

            bool canDraft = MissionSetupRuleSet.CanDraftObjective(context);

            Assert.That(canDraft, Is.False);
        }

        [Test]
        public void CanDraftObjective_ObjectiveAlreadyAssigned_ReturnsFalse()
        {
            IReadOnlyList<MissionObjective> objectives = MissionSetupRuleSet.AssignObjective(
                CreateUnassignedObjectives(), FirstObjectiveIndex, SeatZero);
            MissionDraftContext context = CreateDraftContext() with { CurrentObjectives = objectives };

            bool canDraft = MissionSetupRuleSet.CanDraftObjective(context);

            Assert.That(canDraft, Is.False);
        }

        [Test]
        public void CanDraftObjective_WrongTurnSeatInStandardMission_ReturnsFalse()
        {
            MissionDraftContext context = CreateDraftContext(attemptingSeat: SeatOne, currentDraftSeat: SeatZero);

            bool canDraft = MissionSetupRuleSet.CanDraftObjective(context);

            Assert.That(canDraft, Is.False);
        }

        [TestCase(SpecialMissionRuleType.M20_CaptainAssignsAllObjectivesToOnePlayer)]
        [TestCase(SpecialMissionRuleType.M27_CaptainAssignsAllObjectivesToOnePlayer)]
        public void CanDraftObjective_BlindRuleWithMatchingSoleAssignee_ReturnsTrue(SpecialMissionRuleType specialRule)
        {
            MissionRoleConfiguration roleConfig = new MissionRoleConfiguration
            {
                SoleObjectiveAssigneeSeat = SeatTwo
            };
            MissionDraftContext context = CreateDraftContext(specialRule: specialRule, attemptingSeat: SeatTwo,
                currentDraftSeat: SeatZero) with
            {
                RoleConfig = roleConfig
            };

            bool canDraft = MissionSetupRuleSet.CanDraftObjective(context);

            Assert.That(canDraft, Is.True);
        }

        [TestCase(SpecialMissionRuleType.M20_CaptainAssignsAllObjectivesToOnePlayer)]
        [TestCase(SpecialMissionRuleType.M27_CaptainAssignsAllObjectivesToOnePlayer)]
        public void CanDraftObjective_BlindRuleWithNullRoleConfig_ReturnsFalse(SpecialMissionRuleType specialRule)
        {
            MissionDraftContext context = CreateDraftContext(specialRule: specialRule) with { RoleConfig = null };

            bool canDraft = MissionSetupRuleSet.CanDraftObjective(context);

            Assert.That(canDraft, Is.False);
        }

        [Test]
        public void CanDraftObjective_BlindRuleWithDifferentAttemptingSeat_ReturnsFalse()
        {
            MissionRoleConfiguration roleConfig = new MissionRoleConfiguration
            {
                SoleObjectiveAssigneeSeat = SeatTwo
            };
            MissionDraftContext context = CreateDraftContext(
                specialRule: SpecialMissionRuleType.M20_CaptainAssignsAllObjectivesToOnePlayer,
                attemptingSeat: SeatOne) with
            {
                RoleConfig = roleConfig
            };

            bool canDraft = MissionSetupRuleSet.CanDraftObjective(context);

            Assert.That(canDraft, Is.False);
        }

        [Test]
        public void AssignObjective_TargetIndex_SetsAssignedSeat()
        {
            IReadOnlyList<MissionObjective> objectives = CreateUnassignedObjectives();

            IReadOnlyList<MissionObjective> updatedObjectives = MissionSetupRuleSet.AssignObjective(objectives,
                FirstObjectiveIndex, SeatTwo);

            Assert.That(updatedObjectives[FirstObjectiveIndex].AssignedSeat, Is.EqualTo(SeatTwo));
        }

        [Test]
        public void AssignObjective_HiddenObjective_MarksObjectiveAsRevealed()
        {
            IReadOnlyList<MissionObjective> objectives = CreateHiddenUnassignedObjectives();

            IReadOnlyList<MissionObjective> updatedObjectives = MissionSetupRuleSet.AssignObjective(objectives,
                FirstObjectiveIndex, SeatTwo);

            Assert.That(updatedObjectives[FirstObjectiveIndex].IsRevealed, Is.True);
        }

        [Test]
        public void AssignObjective_TargetIndex_LeavesOtherObjectivesUnassigned()
        {
            IReadOnlyList<MissionObjective> objectives = CreateUnassignedObjectives();

            IReadOnlyList<MissionObjective> updatedObjectives = MissionSetupRuleSet.AssignObjective(objectives,
                FirstObjectiveIndex, SeatTwo);

            Assert.That(updatedObjectives[SecondObjectiveIndex].AssignedSeat, Is.Null);
        }

        [Test]
        public void AssignObjective_TargetIndex_DoesNotMutateSourceList()
        {
            IReadOnlyList<MissionObjective> objectives = CreateUnassignedObjectives();

            MissionSetupRuleSet.AssignObjective(objectives, FirstObjectiveIndex, SeatTwo);

            Assert.That(objectives[FirstObjectiveIndex].AssignedSeat, Is.Null);
        }

        [Test]
        public void AutoAssignAllObjectives_MultipleObjectives_AssignsAllToTargetSeat()
        {
            IReadOnlyList<MissionObjective> objectives = CreateHiddenUnassignedObjectives();

            IReadOnlyList<MissionObjective> updatedObjectives = MissionSetupRuleSet.AutoAssignAllObjectives(objectives,
                SeatOne);

            Assert.That(updatedObjectives.Select(objective => objective.AssignedSeat), Is.All.EqualTo(SeatOne));
        }

        [Test]
        public void AutoAssignAllObjectives_HiddenObjectives_RevealsAllObjectives()
        {
            IReadOnlyList<MissionObjective> objectives = CreateHiddenUnassignedObjectives();

            IReadOnlyList<MissionObjective> updatedObjectives = MissionSetupRuleSet.AutoAssignAllObjectives(objectives,
                SeatOne);

            Assert.That(updatedObjectives.Select(objective => objective.IsRevealed), Is.All.True);
        }

        [Test]
        public void AreAllBlindResponsesRecorded_AllNonCaptainSeatsAnsweredThreePlayers_ReturnsTrue()
        {
            Dictionary<byte, BlindObjectiveCapableResponse> responses =
                new Dictionary<byte, BlindObjectiveCapableResponse>
                {
                    [SeatOne] = BlindObjectiveCapableResponse.Yes,
                    [SeatTwo] = BlindObjectiveCapableResponse.No
                };

            bool areRecorded = MissionSetupRuleSet.AreAllBlindResponsesRecorded(responses, ThreePlayers, SeatZero);

            Assert.That(areRecorded, Is.True);
        }

        [Test]
        public void AreAllBlindResponsesRecorded_AllNonCaptainSeatsAnsweredFourPlayers_ReturnsTrue()
        {
            Dictionary<byte, BlindObjectiveCapableResponse> responses =
                new Dictionary<byte, BlindObjectiveCapableResponse>
                {
                    [SeatZero] = BlindObjectiveCapableResponse.No,
                    [SeatTwo] = BlindObjectiveCapableResponse.Yes,
                    [SeatThree] = BlindObjectiveCapableResponse.Yes
                };

            bool areRecorded = MissionSetupRuleSet.AreAllBlindResponsesRecorded(responses, FourPlayers, SeatOne);

            Assert.That(areRecorded, Is.True);
        }

        [Test]
        public void AreAllBlindResponsesRecorded_NullResponsesDictionary_ReturnsFalse()
        {
            IReadOnlyDictionary<byte, BlindObjectiveCapableResponse> responses = null;

            bool areRecorded = MissionSetupRuleSet.AreAllBlindResponsesRecorded(responses, ThreePlayers, SeatZero);

            Assert.That(areRecorded, Is.False);
        }

        [TestCase(TwoPlayers)]
        [TestCase(FivePlayers)]
        public void AreAllBlindResponsesRecorded_UnsupportedPlayerCount_ReturnsFalse(int playerCount)
        {
            Dictionary<byte, BlindObjectiveCapableResponse> responses =
                new Dictionary<byte, BlindObjectiveCapableResponse>
                {
                    [SeatOne] = BlindObjectiveCapableResponse.Yes
                };

            bool areRecorded = MissionSetupRuleSet.AreAllBlindResponsesRecorded(responses, playerCount, SeatZero);

            Assert.That(areRecorded, Is.False);
        }

        [Test]
        public void AreAllBlindResponsesRecorded_CaptainSeatOutOfRange_ReturnsFalse()
        {
            Dictionary<byte, BlindObjectiveCapableResponse> responses =
                new Dictionary<byte, BlindObjectiveCapableResponse>
                {
                    [SeatZero] = BlindObjectiveCapableResponse.Yes,
                    [SeatOne] = BlindObjectiveCapableResponse.No,
                    [SeatTwo] = BlindObjectiveCapableResponse.Yes
                };

            bool areRecorded = MissionSetupRuleSet.AreAllBlindResponsesRecorded(responses, ThreePlayers, SeatThree);

            Assert.That(areRecorded, Is.False);
        }

        [Test]
        public void AreAllBlindResponsesRecorded_PendingNonCaptainSeat_ReturnsFalse()
        {
            Dictionary<byte, BlindObjectiveCapableResponse> responses =
                new Dictionary<byte, BlindObjectiveCapableResponse>
                {
                    [SeatOne] = BlindObjectiveCapableResponse.Yes,
                    [SeatTwo] = BlindObjectiveCapableResponse.Pending
                };

            bool areRecorded = MissionSetupRuleSet.AreAllBlindResponsesRecorded(responses, ThreePlayers, SeatZero);

            Assert.That(areRecorded, Is.False);
        }

        [Test]
        public void AreAllBlindResponsesRecorded_MissingNonCaptainSeat_ReturnsFalse()
        {
            Dictionary<byte, BlindObjectiveCapableResponse> responses =
                new Dictionary<byte, BlindObjectiveCapableResponse>
                {
                    [SeatOne] = BlindObjectiveCapableResponse.Yes
                };

            bool areRecorded = MissionSetupRuleSet.AreAllBlindResponsesRecorded(responses, ThreePlayers, SeatZero);

            Assert.That(areRecorded, Is.False);
        }

        [Test]
        public void IsRoleConfigurationValid_NullDefinition_ReturnsFalse()
        {
            MissionRoleConfiguration roleConfig = MissionRoleConfiguration.Default;

            bool isValid = MissionSetupRuleSet.IsRoleConfigurationValid(null, roleConfig, ThreePlayers);

            Assert.That(isValid, Is.False);
        }

        [Test]
        public void IsRoleConfigurationValid_NullRoleConfiguration_ReturnsFalse()
        {
            MissionDefinition definition = CreateDefinition(SpecialMissionRuleType.None);

            bool isValid = MissionSetupRuleSet.IsRoleConfigurationValid(definition, null, ThreePlayers);

            Assert.That(isValid, Is.False);
        }

        [Test]
        public void IsRoleConfigurationValid_ZeroPlayerCount_ReturnsFalse()
        {
            MissionDefinition definition = CreateDefinition(SpecialMissionRuleType.None);

            bool isValid = MissionSetupRuleSet.IsRoleConfigurationValid(definition, MissionRoleConfiguration.Default,
                ZeroPlayers);

            Assert.That(isValid, Is.False);
        }

        [Test]
        public void IsRoleConfigurationValid_StandardMission_ReturnsTrue()
        {
            MissionDefinition definition = CreateDefinition(SpecialMissionRuleType.None);

            bool isValid = MissionSetupRuleSet.IsRoleConfigurationValid(definition, MissionRoleConfiguration.Default,
                ThreePlayers);

            Assert.That(isValid, Is.True);
        }

        [Test]
        public void IsRoleConfigurationValid_Mission11ValidSilencedSeat_ReturnsTrue()
        {
            MissionDefinition definition = CreateDefinition(SpecialMissionRuleType.M11_CaptainSilencesOnePlayer);
            MissionRoleConfiguration roleConfig = new MissionRoleConfiguration { SilencedPlayerSeat = SeatOne };

            bool isValid = MissionSetupRuleSet.IsRoleConfigurationValid(definition, roleConfig, ThreePlayers);

            Assert.That(isValid, Is.True);
        }

        [Test]
        public void IsRoleConfigurationValid_Mission11MissingSilencedSeat_ReturnsFalse()
        {
            MissionDefinition definition = CreateDefinition(SpecialMissionRuleType.M11_CaptainSilencesOnePlayer);

            bool isValid = MissionSetupRuleSet.IsRoleConfigurationValid(definition, MissionRoleConfiguration.Default,
                ThreePlayers);

            Assert.That(isValid, Is.False);
        }

        [TestCase(SpecialMissionRuleType.M20_CaptainAssignsAllObjectivesToOnePlayer)]
        [TestCase(SpecialMissionRuleType.M27_CaptainAssignsAllObjectivesToOnePlayer)]
        public void IsRoleConfigurationValid_BlindMissionValidSoleAssignee_ReturnsTrue(
            SpecialMissionRuleType specialRule)
        {
            MissionDefinition definition = CreateDefinition(specialRule);
            MissionRoleConfiguration roleConfig = new MissionRoleConfiguration { SoleObjectiveAssigneeSeat = SeatTwo };

            bool isValid = MissionSetupRuleSet.IsRoleConfigurationValid(definition, roleConfig, ThreePlayers);

            Assert.That(isValid, Is.True);
        }

        [Test]
        public void IsRoleConfigurationValid_Mission33ValidSingleTrickWinner_ReturnsTrue()
        {
            MissionDefinition definition = CreateDefinition(
                SpecialMissionRuleType.M33_SelectedPlayerWinsExactlyOneTrickWithoutSpecialCard);
            MissionRoleConfiguration roleConfig = new MissionRoleConfiguration { SingleTrickWinnerSeat = SeatOne };

            bool isValid = MissionSetupRuleSet.IsRoleConfigurationValid(definition, roleConfig, ThreePlayers);

            Assert.That(isValid, Is.True);
        }

        [Test]
        public void IsRoleConfigurationValid_Mission41ValidFirstAndLastWinner_ReturnsTrue()
        {
            MissionDefinition definition = CreateDefinition(
                SpecialMissionRuleType.M41_SelectedPlayerWinsOnlyFirstAndLastTrickWithoutSpecialCard);
            MissionRoleConfiguration roleConfig = new MissionRoleConfiguration
            {
                FirstAndLastTrickWinnerSeat = SeatTwo
            };

            bool isValid = MissionSetupRuleSet.IsRoleConfigurationValid(definition, roleConfig, ThreePlayers);

            Assert.That(isValid, Is.True);
        }

        [Test]
        public void IsRoleConfigurationValid_Mission50DistinctValidSeats_ReturnsTrue()
        {
            MissionDefinition definition = CreateDefinition(SpecialMissionRuleType.M50_SplitTrickWinsDistribution);
            MissionRoleConfiguration roleConfig = new MissionRoleConfiguration
            {
                FirstFourTricksWinnerSeat = SeatZero,
                LastTrickWinnerSeat = SeatTwo
            };

            bool isValid = MissionSetupRuleSet.IsRoleConfigurationValid(definition, roleConfig, FourPlayers);

            Assert.That(isValid, Is.True);
        }

        [Test]
        public void IsRoleConfigurationValid_Mission50DuplicateSeats_ReturnsFalse()
        {
            MissionDefinition definition = CreateDefinition(SpecialMissionRuleType.M50_SplitTrickWinsDistribution);
            MissionRoleConfiguration roleConfig = new MissionRoleConfiguration
            {
                FirstFourTricksWinnerSeat = SeatOne,
                LastTrickWinnerSeat = SeatOne
            };

            bool isValid = MissionSetupRuleSet.IsRoleConfigurationValid(definition, roleConfig, FourPlayers);

            Assert.That(isValid, Is.False);
        }

        [Test]
        public void IsRoleConfigurationValid_Mission50SeatOutOfBounds_ReturnsFalse()
        {
            MissionDefinition definition = CreateDefinition(SpecialMissionRuleType.M50_SplitTrickWinsDistribution);
            MissionRoleConfiguration roleConfig = new MissionRoleConfiguration
            {
                FirstFourTricksWinnerSeat = SeatZero,
                LastTrickWinnerSeat = OutOfBoundsSeat
            };

            bool isValid = MissionSetupRuleSet.IsRoleConfigurationValid(definition, roleConfig, FourPlayers);

            Assert.That(isValid, Is.False);
        }

        [Test]
        public void CanPassObjectiveDraft_ValidStandardDraftTurnWithPendingObjectives_ReturnsTrue()
        {
            MissionDraftContext context = CreateDraftContext();

            bool canPass = MissionSetupRuleSet.CanPassObjectiveDraft(context);

            Assert.That(canPass, Is.True);
        }

        [Test]
        public void CanPassObjectiveDraft_WrongTurnSeat_ReturnsFalse()
        {
            MissionDraftContext context = CreateDraftContext(attemptingSeat: SeatOne, currentDraftSeat: SeatZero);

            bool canPass = MissionSetupRuleSet.CanPassObjectiveDraft(context);

            Assert.That(canPass, Is.False);
        }

        [Test]
        public void CanPassObjectiveDraft_BlindObjectiveMission_ReturnsFalse()
        {
            MissionDraftContext context = CreateDraftContext(
                specialRule: SpecialMissionRuleType.M20_CaptainAssignsAllObjectivesToOnePlayer);

            bool canPass = MissionSetupRuleSet.CanPassObjectiveDraft(context);

            Assert.That(canPass, Is.False);
        }

        [Test]
        public void CanPassObjectiveDraft_AllObjectivesAssigned_ReturnsFalse()
        {
            IReadOnlyList<MissionObjective> assignedObjectives = MissionSetupRuleSet.AutoAssignAllObjectives(
                CreateUnassignedObjectives(), SeatZero);
            MissionDraftContext context = CreateDraftContext() with { CurrentObjectives = assignedObjectives };

            bool canPass = MissionSetupRuleSet.CanPassObjectiveDraft(context);

            Assert.That(canPass, Is.False);
        }

        [Test]
        public void AdvanceObjectiveDraft_ObjectiveSelected_RotatesSeatClockwise()
        {
            MissionAttemptState attempt = CreateAttemptState(SeatTwo, TwoConsecutivePasses);

            MissionAttemptState updated = MissionSetupRuleSet.AdvanceObjectiveDraft(attempt, true);

            Assert.That(updated.CurrentObjectiveDraftSeat, Is.EqualTo(SeatZero));
        }

        [Test]
        public void AdvanceObjectiveDraft_ObjectiveSelected_ResetsConsecutivePassCount()
        {
            MissionAttemptState attempt = CreateAttemptState(SeatOne, TwoConsecutivePasses);

            MissionAttemptState updated = MissionSetupRuleSet.AdvanceObjectiveDraft(attempt, true);

            Assert.That(updated.ConsecutiveObjectiveDraftPassCount, Is.EqualTo(ZeroConsecutivePasses));
        }

        [Test]
        public void AdvanceObjectiveDraft_PassBelowPlayerCount_IncrementsConsecutivePassCount()
        {
            MissionAttemptState attempt = CreateAttemptState(SeatZero, OneConsecutivePass);

            MissionAttemptState updated = MissionSetupRuleSet.AdvanceObjectiveDraft(attempt, false);

            Assert.That(updated.ConsecutiveObjectiveDraftPassCount, Is.EqualTo(TwoConsecutivePasses));
        }

        [Test]
        public void AdvanceObjectiveDraft_PassReachingPlayerCount_ResetsConsecutivePassCount()
        {
            MissionAttemptState attempt = CreateAttemptState(SeatTwo, TwoConsecutivePasses);

            MissionAttemptState updated = MissionSetupRuleSet.AdvanceObjectiveDraft(attempt, false);

            Assert.That(updated.ConsecutiveObjectiveDraftPassCount, Is.EqualTo(ZeroConsecutivePasses));
        }

        [TestCase(SpecialMissionRuleType.M20_CaptainAssignsAllObjectivesToOnePlayer)]
        [TestCase(SpecialMissionRuleType.M27_CaptainAssignsAllObjectivesToOnePlayer)]
        public void IsBlindObjectiveAssignmentRule_BlindSpecialRule_ReturnsTrue(SpecialMissionRuleType specialRule)
        {
            SpecialMissionRuleType evaluatedRule = specialRule;

            bool isBlindRule = MissionSetupRuleSet.IsBlindObjectiveAssignmentRule(evaluatedRule);

            Assert.That(isBlindRule, Is.True);
        }

        [TestCase(SpecialMissionRuleType.None)]
        [TestCase(SpecialMissionRuleType.M11_CaptainSilencesOnePlayer)]
        [TestCase(SpecialMissionRuleType.M50_SplitTrickWinsDistribution)]
        public void IsBlindObjectiveAssignmentRule_NonBlindSpecialRule_ReturnsFalse(SpecialMissionRuleType specialRule)
        {
            SpecialMissionRuleType evaluatedRule = specialRule;

            bool isBlindRule = MissionSetupRuleSet.IsBlindObjectiveAssignmentRule(evaluatedRule);

            Assert.That(isBlindRule, Is.False);
        }

        private static MissionDefinition CreateDefinition(SpecialMissionRuleType specialRule)
        {
            return new MissionDefinition
            {
                MissionNumber = MissionProgressionPolicy.MinimumMissionNumber,
                SpecialRule = specialRule
            };
        }

        private static IReadOnlyList<MissionObjective> CreateUnassignedObjectives()
        {
            return new[]
            {
                new MissionObjective { CardId = FirstObjectiveCardId, IsRevealed = true },
                new MissionObjective { CardId = SecondObjectiveCardId, IsRevealed = true }
            };
        }

        private static IReadOnlyList<MissionObjective> CreateHiddenUnassignedObjectives()
        {
            return new[]
            {
                new MissionObjective { CardId = FirstObjectiveCardId, IsRevealed = false },
                new MissionObjective { CardId = SecondObjectiveCardId, IsRevealed = false }
            };
        }

        private static MissionDraftContext CreateDraftContext(
            SpecialMissionRuleType specialRule = SpecialMissionRuleType.None, byte attemptingSeat = SeatZero,
            byte currentDraftSeat = SeatZero)
        {
            return new MissionDraftContext
            {
                Definition = CreateDefinition(specialRule),
                CurrentObjectives = CreateUnassignedObjectives(),
                ObjectiveIndex = FirstObjectiveIndex,
                AttemptingSeat = attemptingSeat,
                CurrentObjectiveDraftSeat = currentDraftSeat,
                CaptainSeat = SeatZero,
                RoleConfig = MissionRoleConfiguration.Default,
                PlayerCount = ThreePlayers
            };
        }

        private static MissionAttemptState CreateAttemptState(byte draftSeat, int consecutivePasses)
        {
            return new MissionAttemptState
            {
                PlayerCount = ThreePlayers,
                CurrentObjectiveDraftSeat = draftSeat,
                ConsecutiveObjectiveDraftPassCount = consecutivePasses
            };
        }
    }
}
