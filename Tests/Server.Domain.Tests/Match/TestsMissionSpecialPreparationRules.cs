using System.Collections.Generic;
using System.Linq;
using Domain;
using NUnit.Framework;

namespace Server.Domain.Tests.Match
{
    [TestFixture]
    public sealed class TestsMissionSpecialPreparationRules
    {
        private const int ZeroObjectivesCount = 0;
        private const int TwoObjectivesCount = 2;
        private const int ThreePlayers = LobbyRoomRules.MinimumPlayerLimit;
        private const int FourPlayers = LobbyRoomRules.MaximumPlayerLimit;

        private const int NegativeSeat = -1;
        private const byte SeatZero = 0;
        private const byte SeatOne = 1;
        private const byte SeatTwo = 2;
        private const byte SeatThree = 3;

        private const int FirstObjectiveCardId = 1;
        private const int SecondObjectiveCardId = 10;

        [Test]
        public void GetInitialPhase_StandardMissionWithoutObjectives_ReturnsPlayingTricks()
        {
            MissionDefinition definition = CreateDefinition(SpecialMissionRuleType.None, ZeroObjectivesCount);

            MissionAttemptPhase phase = MissionSpecialPreparationPolicy.GetInitialPhase(definition);

            Assert.That(phase, Is.EqualTo(MissionAttemptPhase.PlayingTricks));
        }

        [Test]
        public void GetInitialPhase_StandardMissionWithObjectives_ReturnsObjectiveDrafting()
        {
            MissionDefinition definition = CreateDefinition(SpecialMissionRuleType.None, TwoObjectivesCount);

            MissionAttemptPhase phase = MissionSpecialPreparationPolicy.GetInitialPhase(definition);

            Assert.That(phase, Is.EqualTo(MissionAttemptPhase.ObjectiveDrafting));
        }

        [TestCase(SpecialMissionRuleType.M11_CaptainSilencesOnePlayer)]
        [TestCase(SpecialMissionRuleType.M20_CaptainAssignsAllObjectivesToOnePlayer)]
        [TestCase(SpecialMissionRuleType.M27_CaptainAssignsAllObjectivesToOnePlayer)]
        [TestCase(SpecialMissionRuleType.M33_SelectedPlayerWinsExactlyOneTrickWithoutSpecialCard)]
        [TestCase(SpecialMissionRuleType.M41_SelectedPlayerWinsOnlyFirstAndLastTrickWithoutSpecialCard)]
        [TestCase(SpecialMissionRuleType.M46_SeatLeftOfHeartNineWinsAllHearts)]
        [TestCase(SpecialMissionRuleType.M50_SplitTrickWinsDistribution)]
        public void GetInitialPhase_SpecialPreparationMission_ReturnsRoleAndPreparation(
            SpecialMissionRuleType specialRule)
        {
            MissionDefinition definition = CreateDefinition(specialRule, ZeroObjectivesCount);

            MissionAttemptPhase phase = MissionSpecialPreparationPolicy.GetInitialPhase(definition);

            Assert.That(phase, Is.EqualTo(MissionAttemptPhase.RoleAndPreparation));
        }

        [TestCase(SpecialMissionRuleType.M11_CaptainSilencesOnePlayer)]
        [TestCase(SpecialMissionRuleType.M33_SelectedPlayerWinsExactlyOneTrickWithoutSpecialCard)]
        [TestCase(SpecialMissionRuleType.M41_SelectedPlayerWinsOnlyFirstAndLastTrickWithoutSpecialCard)]
        public void CanAssignRole_CaptainInRolePreparationSingleRoleRule_ReturnsTrue(SpecialMissionRuleType specialRule)
        {
            MissionRoleAssignmentContext context = CreateRoleContext(specialRule: specialRule);

            bool canAssign = MissionSpecialPreparationPolicy.CanAssignRole(context);

            Assert.That(canAssign, Is.True);
        }

        [TestCase(SpecialMissionRuleType.M20_CaptainAssignsAllObjectivesToOnePlayer)]
        [TestCase(SpecialMissionRuleType.M27_CaptainAssignsAllObjectivesToOnePlayer)]
        public void CanAssignRole_BlindRuleWithAllResponsesAndNonCaptainTarget_ReturnsTrue(
            SpecialMissionRuleType specialRule)
        {
            MissionRoleAssignmentContext context = CreateRoleContext(specialRule: specialRule, selectedSeat: SeatOne,
                responsesBySeat: CreateCompleteBlindResponses());

            bool canAssign = MissionSpecialPreparationPolicy.CanAssignRole(context);

            Assert.That(canAssign, Is.True);
        }

        [Test]
        public void CanAssignRole_BlindRuleTargetingCaptainSeat_ReturnsFalse()
        {
            MissionRoleAssignmentContext context = CreateRoleContext(
                specialRule: SpecialMissionRuleType.M20_CaptainAssignsAllObjectivesToOnePlayer, selectedSeat: SeatZero,
                responsesBySeat: CreateCompleteBlindResponses());

            bool canAssign = MissionSpecialPreparationPolicy.CanAssignRole(context);

            Assert.That(canAssign, Is.False);
        }

        [Test]
        public void CanAssignRole_BlindRuleWithMissingResponses_ReturnsFalse()
        {
            MissionRoleAssignmentContext context = CreateRoleContext(
                specialRule: SpecialMissionRuleType.M20_CaptainAssignsAllObjectivesToOnePlayer, selectedSeat: SeatOne,
                responsesBySeat: new Dictionary<byte, BlindObjectiveCapableResponse>());

            bool canAssign = MissionSpecialPreparationPolicy.CanAssignRole(context);

            Assert.That(canAssign, Is.False);
        }

        [Test]
        public void CanAssignRole_NullContext_ReturnsFalse()
        {
            MissionRoleAssignmentContext context = null;

            bool canAssign = MissionSpecialPreparationPolicy.CanAssignRole(context);

            Assert.That(canAssign, Is.False);
        }

        [Test]
        public void CanAssignRole_NullAttempt_ReturnsFalse()
        {
            MissionRoleAssignmentContext context = CreateRoleContext() with { Attempt = null };

            bool canAssign = MissionSpecialPreparationPolicy.CanAssignRole(context);

            Assert.That(canAssign, Is.False);
        }

        [Test]
        public void CanAssignRole_NullDefinition_ReturnsFalse()
        {
            MissionRoleAssignmentContext context = CreateRoleContext() with { Definition = null };

            bool canAssign = MissionSpecialPreparationPolicy.CanAssignRole(context);

            Assert.That(canAssign, Is.False);
        }

        [TestCase(SpecialMissionRuleType.None)]
        [TestCase(SpecialMissionRuleType.M46_SeatLeftOfHeartNineWinsAllHearts)]
        [TestCase(SpecialMissionRuleType.M50_SplitTrickWinsDistribution)]
        public void CanAssignRole_RuleNotRequiringSingleRoleSelection_ReturnsFalse(SpecialMissionRuleType specialRule)
        {
            MissionRoleAssignmentContext context = CreateRoleContext(specialRule: specialRule);

            bool canAssign = MissionSpecialPreparationPolicy.CanAssignRole(context);

            Assert.That(canAssign, Is.False);
        }

        [Test]
        public void CanAssignRole_WrongAttemptPhase_ReturnsFalse()
        {
            MissionRoleAssignmentContext context = CreateRoleContext() with
            {
                Attempt = CreateRoleAttempt(MissionAttemptPhase.PlayingTricks)
            };

            bool canAssign = MissionSpecialPreparationPolicy.CanAssignRole(context);

            Assert.That(canAssign, Is.False);
        }

        [Test]
        public void CanAssignRole_ActingParticipantNotCaptain_ReturnsFalse()
        {
            MissionRoleAssignmentContext context = CreateRoleContext() with { ActingParticipantSeat = SeatOne };

            bool canAssign = MissionSpecialPreparationPolicy.CanAssignRole(context);

            Assert.That(canAssign, Is.False);
        }

        [TestCase(NegativeSeat)]
        [TestCase(ThreePlayers)]
        public void CanAssignRole_SelectedSeatOutOfRange_ReturnsFalse(int selectedSeat)
        {
            MissionRoleAssignmentContext context = CreateRoleContext(selectedSeat: selectedSeat);

            bool canAssign = MissionSpecialPreparationPolicy.CanAssignRole(context);

            Assert.That(canAssign, Is.False);
        }

        [Test]
        public void AssignRole_Mission11_SetsSilencedPlayerSeat()
        {
            MissionRoleAssignmentContext context = CreateRoleContext(
                specialRule: SpecialMissionRuleType.M11_CaptainSilencesOnePlayer, selectedSeat: SeatTwo);

            MissionAttemptState updated = MissionSpecialPreparationPolicy.AssignRole(context);

            Assert.That(updated.RoleConfig.SilencedPlayerSeat, Is.EqualTo(SeatTwo));
        }

        [Test]
        public void AssignRole_Mission11_TransitionsToObjectiveDraftingPhase()
        {
            MissionRoleAssignmentContext context = CreateRoleContext(
                specialRule: SpecialMissionRuleType.M11_CaptainSilencesOnePlayer, selectedSeat: SeatTwo);

            MissionAttemptState updated = MissionSpecialPreparationPolicy.AssignRole(context);

            Assert.That(updated.Phase, Is.EqualTo(MissionAttemptPhase.ObjectiveDrafting));
        }

        [Test]
        public void AssignRole_Mission20_SetsSoleObjectiveAssigneeSeat()
        {
            MissionRoleAssignmentContext context = CreateRoleContext(
                specialRule: SpecialMissionRuleType.M20_CaptainAssignsAllObjectivesToOnePlayer, selectedSeat: SeatOne);

            MissionAttemptState updated = MissionSpecialPreparationPolicy.AssignRole(context);

            Assert.That(updated.RoleConfig.SoleObjectiveAssigneeSeat, Is.EqualTo(SeatOne));
        }

        [Test]
        public void AssignRole_Mission20_AutoAssignsAllObjectivesToSelectedSeat()
        {
            MissionRoleAssignmentContext context = CreateRoleContext(
                specialRule: SpecialMissionRuleType.M20_CaptainAssignsAllObjectivesToOnePlayer, selectedSeat: SeatOne);

            MissionAttemptState updated = MissionSpecialPreparationPolicy.AssignRole(context);

            Assert.That(updated.Objectives.Select(objective => objective.AssignedSeat), Is.All.EqualTo(SeatOne));
        }

        [Test]
        public void AssignRole_Mission20_TransitionsToPlayingTricksPhase()
        {
            MissionRoleAssignmentContext context = CreateRoleContext(
                specialRule: SpecialMissionRuleType.M20_CaptainAssignsAllObjectivesToOnePlayer, selectedSeat: SeatOne);

            MissionAttemptState updated = MissionSpecialPreparationPolicy.AssignRole(context);

            Assert.That(updated.Phase, Is.EqualTo(MissionAttemptPhase.PlayingTricks));
        }

        [Test]
        public void AssignRole_Mission33_SetsSingleTrickWinnerSeat()
        {
            MissionRoleAssignmentContext context = CreateRoleContext(
                specialRule: SpecialMissionRuleType.M33_SelectedPlayerWinsExactlyOneTrickWithoutSpecialCard,
                selectedSeat: SeatTwo);

            MissionAttemptState updated = MissionSpecialPreparationPolicy.AssignRole(context);

            Assert.That(updated.RoleConfig.SingleTrickWinnerSeat, Is.EqualTo(SeatTwo));
        }

        [Test]
        public void AssignRole_Mission41WithNullRoleConfig_SetsFirstAndLastTrickWinnerSeat()
        {
            MissionRoleAssignmentContext context = CreateRoleContext(
                specialRule: SpecialMissionRuleType.M41_SelectedPlayerWinsOnlyFirstAndLastTrickWithoutSpecialCard,
                selectedSeat: SeatOne);

            MissionAttemptState updated = MissionSpecialPreparationPolicy.AssignRole(context);

            Assert.That(updated.RoleConfig.FirstAndLastTrickWinnerSeat, Is.EqualTo(SeatOne));
        }

        [Test]
        public void CanAssignTrickDistribution_ValidMission50Context_ReturnsTrue()
        {
            MissionTrickDistributionContext context = CreateDistributionContext();

            bool canAssign = MissionSpecialPreparationPolicy.CanAssignTrickDistribution(context);

            Assert.That(canAssign, Is.True);
        }

        [Test]
        public void CanAssignTrickDistribution_NullContext_ReturnsFalse()
        {
            MissionTrickDistributionContext context = null;

            bool canAssign = FinalMissionSpecialPreparationPolicy.CanAssignTrickDistribution(context);

            Assert.That(canAssign, Is.False);
        }

        [Test]
        public void CanAssignTrickDistribution_NonMission50Rule_ReturnsFalse()
        {
            MissionTrickDistributionContext context = CreateDistributionContext(
                specialRule: SpecialMissionRuleType.None);

            bool canAssign = MissionSpecialPreparationPolicy.CanAssignTrickDistribution(context);

            Assert.That(canAssign, Is.False);
        }

        [Test]
        public void CanAssignTrickDistribution_WrongPhase_ReturnsFalse()
        {
            MissionTrickDistributionContext context = CreateDistributionContext() with
            {
                Attempt = CreateDistributionAttempt(MissionAttemptPhase.PlayingTricks)
            };

            bool canAssign = MissionSpecialPreparationPolicy.CanAssignTrickDistribution(context);

            Assert.That(canAssign, Is.False);
        }

        [Test]
        public void CanAssignTrickDistribution_ActingParticipantNotCaptain_ReturnsFalse()
        {
            MissionTrickDistributionContext context = CreateDistributionContext() with
            {
                ActingParticipantSeat = SeatOne
            };

            bool canAssign = MissionSpecialPreparationPolicy.CanAssignTrickDistribution(context);

            Assert.That(canAssign, Is.False);
        }

        [Test]
        public void CanAssignTrickDistribution_EqualDistributionSeats_ReturnsFalse()
        {
            MissionTrickDistributionContext context = CreateDistributionContext(firstFourSeat: SeatOne,
                lastTrickSeat: SeatOne);

            bool canAssign = MissionSpecialPreparationPolicy.CanAssignTrickDistribution(context);

            Assert.That(canAssign, Is.False);
        }

        [TestCase(NegativeSeat, SeatOne)]
        [TestCase(FourPlayers, SeatOne)]
        [TestCase(SeatZero, NegativeSeat)]
        [TestCase(SeatZero, FourPlayers)]
        public void CanAssignTrickDistribution_DistributionSeatOutOfRange_ReturnsFalse(int firstFourSeat,
            int lastTrickSeat)
        {
            MissionTrickDistributionContext context = CreateDistributionContext(firstFourSeat: firstFourSeat,
                lastTrickSeat: lastTrickSeat);

            bool canAssign = MissionSpecialPreparationPolicy.CanAssignTrickDistribution(context);

            Assert.That(canAssign, Is.False);
        }

        [Test]
        public void AssignTrickDistribution_ValidContext_SetsFirstFourTricksWinnerSeat()
        {
            MissionTrickDistributionContext context = CreateDistributionContext(firstFourSeat: SeatOne,
                lastTrickSeat: SeatThree);

            MissionAttemptState updated = MissionSpecialPreparationPolicy.AssignTrickDistribution(context);

            Assert.That(updated.RoleConfig.FirstFourTricksWinnerSeat, Is.EqualTo(SeatOne));
        }

        [Test]
        public void AssignTrickDistribution_ValidContext_SetsLastTrickWinnerSeat()
        {
            MissionTrickDistributionContext context = CreateDistributionContext(firstFourSeat: SeatOne,
                lastTrickSeat: SeatThree);

            MissionAttemptState updated = MissionSpecialPreparationPolicy.AssignTrickDistribution(context);

            Assert.That(updated.RoleConfig.LastTrickWinnerSeat, Is.EqualTo(SeatThree));
        }

        [Test]
        public void AssignTrickDistribution_ValidContext_TransitionsToPlayingTricksPhase()
        {
            MissionTrickDistributionContext context = CreateDistributionContext();

            MissionAttemptState updated = MissionSpecialPreparationPolicy.AssignTrickDistribution(context);

            Assert.That(updated.Phase, Is.EqualTo(MissionAttemptPhase.PlayingTricks));
        }

        [Test]
        public void GetRequiredHeartCaptureSeat_NullRoleConfiguration_ReturnsNull()
        {
            MissionRoleConfiguration roles = null;

            byte? requiredSeat = MissionSpecialPreparationPolicy.GetRequiredHeartCaptureSeat(roles, ThreePlayers);

            Assert.That(requiredSeat, Is.Null);
        }

        [Test]
        public void GetRequiredHeartCaptureSeat_UnassignedHeartNineOwner_ReturnsNull()
        {
            MissionRoleConfiguration roles = MissionRoleConfiguration.Default;

            byte? requiredSeat = MissionSpecialPreparationPolicy.GetRequiredHeartCaptureSeat(roles, ThreePlayers);

            Assert.That(requiredSeat, Is.Null);
        }

        [TestCase(SeatZero, ThreePlayers, SeatOne)]
        [TestCase(SeatTwo, ThreePlayers, SeatZero)]
        [TestCase(SeatThree, FourPlayers, SeatZero)]
        public void GetRequiredHeartCaptureSeat_AssignedHeartNineOwner_ReturnsNextClockwiseSeat(byte heartNineOwnerSeat,
            int playerCount, byte expectedRequiredSeat)
        {
            MissionRoleConfiguration roles = new MissionRoleConfiguration
            {
                HeartNineOwnerSeat = heartNineOwnerSeat
            };

            byte? requiredSeat = MissionSpecialPreparationPolicy.GetRequiredHeartCaptureSeat(roles, playerCount);

            Assert.That(requiredSeat, Is.EqualTo(expectedRequiredSeat));
        }

        private static MissionDefinition CreateDefinition(SpecialMissionRuleType specialRule, int objectiveCount)
        {
            return new MissionDefinition
            {
                MissionNumber = MissionProgressionPolicy.MinimumMissionNumber,
                ObjectiveCardCount = objectiveCount,
                SpecialRule = specialRule
            };
        }

        private static IReadOnlyDictionary<byte, BlindObjectiveCapableResponse> CreateCompleteBlindResponses()
        {
            return new Dictionary<byte, BlindObjectiveCapableResponse>
            {
                [SeatOne] = BlindObjectiveCapableResponse.Yes,
                [SeatTwo] = BlindObjectiveCapableResponse.No
            };
        }

        private static MissionAttemptState CreateRoleAttempt(MissionAttemptPhase phase)
        {
            return new MissionAttemptState
            {
                Phase = phase,
                CaptainSeat = SeatZero,
                PlayerCount = ThreePlayers,
                RoleConfig = null,
                Objectives = new[]
                {
                    new MissionObjective { CardId = FirstObjectiveCardId, IsRevealed = false },
                    new MissionObjective { CardId = SecondObjectiveCardId, IsRevealed = false }
                }
            };
        }

        private static MissionRoleAssignmentContext CreateRoleContext(
            SpecialMissionRuleType specialRule = SpecialMissionRuleType.M11_CaptainSilencesOnePlayer,
            int selectedSeat = SeatOne, IReadOnlyDictionary<byte, BlindObjectiveCapableResponse> responsesBySeat = null)
        {
            return new MissionRoleAssignmentContext
            {
                Attempt = CreateRoleAttempt(MissionAttemptPhase.RoleAndPreparation),
                Definition = CreateDefinition(specialRule, TwoObjectivesCount),
                ActingParticipantSeat = SeatZero,
                SelectedParticipantSeat = selectedSeat,
                ResponsesBySeat = responsesBySeat
            };
        }

        private static MissionAttemptState CreateDistributionAttempt(MissionAttemptPhase phase)
        {
            return new MissionAttemptState
            {
                Phase = phase,
                CaptainSeat = SeatZero,
                PlayerCount = FourPlayers,
                RoleConfig = null
            };
        }

        private static MissionTrickDistributionContext CreateDistributionContext(
            SpecialMissionRuleType specialRule = SpecialMissionRuleType.M50_SplitTrickWinsDistribution,
            int firstFourSeat = SeatZero, int lastTrickSeat = SeatTwo)
        {
            return new MissionTrickDistributionContext
            {
                Attempt = CreateDistributionAttempt(MissionAttemptPhase.RoleAndPreparation),
                Definition = CreateDefinition(specialRule, ZeroObjectivesCount),
                ActingParticipantSeat = SeatZero,
                FirstFourTricksWinnerSeat = firstFourSeat,
                LastTrickWinnerSeat = lastTrickSeat
            };
        }
    }
}
