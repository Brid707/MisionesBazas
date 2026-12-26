using System;
using System.Collections.Generic;
using TrickTakingMissions.Rules.Enums;
using TrickTakingMissions.Rules.Models;

namespace Domain
{
    /// <summary>
    /// Provides the official catalog of the 50 missions, their required objectives, order tokens,
    /// and gameplay constraints.
    /// </summary>
    public static class MissionCatalog
    {
        public const int MinimumMissionNumber = 1;
        public const int MaximumMissionNumber = 50;

        private const int Mission01Number = 1;
        private const int Mission02Number = 2;
        private const int Mission03Number = 3;
        private const int Mission04Number = 4;
        private const int Mission05Number = 5;
        private const int Mission06Number = 6;
        private const int Mission07Number = 7;
        private const int Mission08Number = 8;
        private const int Mission09Number = 9;
        private const int Mission10Number = 10;
        private const int Mission11Number = 11;
        private const int Mission12Number = 12;
        private const int Mission13Number = 13;
        private const int Mission14Number = 14;
        private const int Mission15Number = 15;
        private const int Mission16Number = 16;
        private const int Mission17Number = 17;
        private const int Mission18Number = 18;
        private const int Mission19Number = 19;
        private const int Mission20Number = 20;
        private const int Mission21Number = 21;
        private const int Mission22Number = 22;
        private const int Mission23Number = 23;
        private const int Mission24Number = 24;
        private const int Mission25Number = 25;
        private const int Mission26Number = 26;
        private const int Mission27Number = 27;
        private const int Mission28Number = 28;
        private const int Mission29Number = 29;
        private const int Mission30Number = 30;
        private const int Mission31Number = 31;
        private const int Mission32Number = 32;
        private const int Mission33Number = 33;
        private const int Mission34Number = 34;
        private const int Mission35Number = 35;
        private const int Mission36Number = 36;
        private const int Mission37Number = 37;
        private const int Mission38Number = 38;
        private const int Mission39Number = 39;
        private const int Mission40Number = 40;
        private const int Mission41Number = 41;
        private const int Mission42Number = 42;
        private const int Mission43Number = 43;
        private const int Mission44Number = 44;
        private const int Mission45Number = 45;
        private const int Mission46Number = 46;
        private const int Mission47Number = 47;
        private const int Mission48Number = 48;
        private const int Mission49Number = 49;
        private const int Mission50Number = 50;

        private const int ZeroObjectivesCount = 0;
        private const int OneObjectiveCount = 1;
        private const int TwoObjectivesCount = 2;
        private const int ThreeObjectivesCount = 3;
        private const int FourObjectivesCount = 4;
        private const int FiveObjectivesCount = 5;
        private const int SixObjectivesCount = 6;
        private const int SevenObjectivesCount = 7;
        private const int EightObjectivesCount = 8;
        private const int NineObjectivesCount = 9;
        private const int TenObjectivesCount = 10;

        private const string Mission01Description = "Complete 1 objective.";
        private const string Mission02Description = "Complete 2 objectives.";
        private const string Mission03Description = "Complete 2 objectives in strict order (1, 2).";
        private const string Mission04Description = "Complete 3 objectives.";
        private const string Mission05Description = "One player must not win any tricks.";
        private const string Mission06Description = "Complete 3 objectives (> before >>). Interference active.";
        private const string Mission07Description = "Complete 3 objectives (Omega token completed last).";
        private const string Mission08Description = "Complete 3 objectives in strict order (1, 2, 3).";
        private const string Mission09Description = "A non-special card with value 1 must win a trick.";
        private const string Mission10Description = "Complete 4 objectives.";
        private const string Mission11Description = "Complete 4 objectives (token 1 first). Commander selects a " +
            "player who cannot communicate.";
        private const string Mission12Description = "Complete 4 objectives (Omega token completed last).";
        private const string Mission13Description = "A trick must be won with each of the special cards.";
        private const string Mission14Description = "Complete 4 objectives (>, >>, >>> in relative precedence). " +
            "Interference active.";
        private const string Mission15Description = "Complete 4 objectives in strict order (1, 2, 3, 4).";
        private const string Mission16Description = "No trick must be won with a card of value 9.";
        private const string Mission17Description = "Complete 2 objectives. No trick must be won with a card of " +
            "value 9.";
        private const string Mission18Description = "Complete 5 objectives. Communication disrupted until trick 2.";
        private const string Mission19Description = "Complete 5 objectives (token 1 first). Communication disrupted " +
            "until trick 3.";
        private const string Mission20Description = "Complete 2 objectives. Commander assigns all objectives to a " +
            "single player.";
        private const string Mission21Description = "Complete 5 objectives (token 1 before token 2).";
        private const string Mission22Description = "Complete 5 objectives in relative precedence (>, >>, >>>, >>>>).";
        private const string Mission23Description = "Complete 5 objectives in strict order (1, 2, 3, 4, 5).";
        private const string Mission24Description = "Complete 6 objectives.";
        private const string Mission25Description = "Complete 6 objectives (> before >>). Interference active.";
        private const string Mission26Description = "Two non-special cards with value 1 must win a trick.";
        private const string Mission27Description = "Complete 3 objectives. Commander assigns all objectives to a " +
            "single player.";
        private const string Mission28Description = "Complete 6 objectives (token 1 first, Omega last). " +
            "Communication disrupted until trick 3.";
        private const string Mission29Description = "Interference active. At no point may any player have won more " +
            "than two tricks more than any other player.";
        private const string Mission30Description = "Complete 6 objectives in relative precedence (>, >>, >>>).";
        private const string Mission31Description = "Complete 6 objectives in strict order (1, 2, 3).";
        private const string Mission32Description = "Complete 7 objectives.";
        private const string Mission33Description = "Commander selects a player to win exactly one trick without " +
            "using a special card.";
        private const string Mission34Description = "Commander must win first and last trick. No player may " +
            "have won more than two tricks more than any other player.";
        private const string Mission35Description = "Complete 7 objectives in relative precedence (>, >>, >>>).";
        private const string Mission36Description = "Complete 7 objectives in strict order (1, 2).";
        private const string Mission37Description = "Complete 4 objectives.";
        private const string Mission38Description = "Complete 8 objectives.";
        private const string Mission39Description = "Complete 8 objectives in relative precedence (>, >>, >>>).";
        private const string Mission40Description = "Complete 8 objectives in strict order (1, 2, 3).";
        private const string Mission41Description = "Commander selects a player to win only the first and last " +
            "trick without using a special card.";
        private const string Mission42Description = "Complete 9 objectives.";
        private const string Mission43Description = "Complete 9 objectives.";
        private const string Mission44Description = "Each special card must win a trick in ascending order " +
            "(Diamond, Club, Heart, Spade).";
        private const string Mission45Description = "Complete 9 objectives in relative precedence (>, >>, >>>).";
        private const string Mission46Description = "Player with Heart 9 must identify themselves. Player to their " +
            "left must win all Heart cards.";
        private const string Mission47Description = "Complete 10 objectives.";
        private const string Mission48Description = "Complete 3 objectives. The Omega objective must be completed " +
            "in the final trick.";
        private const string Mission49Description = "Complete 10 objectives in relative precedence (>, >>, >>>).";
        private const string Mission50Description = "One player must win the first four tricks, another the last " +
            "trick, and remaining players must win the rest. Commander assigns roles.";

        private static readonly IReadOnlyDictionary<int, MissionDefinition> Missions = BuildCatalog();
        private static readonly IReadOnlyList<MissionDefinition> AllMissions = BuildAllMissionsList(Missions);

        /// <summary>
        /// Retrieves the immutable mission definition for the specified mission number.
        /// </summary>
        /// <param name="missionNumber">
        /// The mission number between <see cref="MinimumMissionNumber"/> and <see cref="MaximumMissionNumber"/>.
        /// </param>
        /// <returns>The official <see cref="MissionDefinition"/>.</returns>
        /// <exception cref="ArgumentOutOfRangeException">
        /// Thrown when the mission number is outside supported bounds.
        /// </exception>
        public static MissionDefinition GetMission(int missionNumber)
        {
            return Missions[missionNumber];
        }

        /// <summary>
        /// Retrieves all 50 official mission definitions ordered by mission number.
        /// </summary>
        /// <returns>An immutable list containing all 50 mission definitions.</returns>
        public static IReadOnlyList<MissionDefinition> GetAllMissions()
        {
            return AllMissions;
        }

        private static IReadOnlyList<MissionDefinition> BuildAllMissionsList(
            IReadOnlyDictionary<int, MissionDefinition> missions)
        {
            var orderedMissions = new List<MissionDefinition>(missions.Count);

            for (int missionIndex = MinimumMissionNumber; missionIndex <= MaximumMissionNumber; missionIndex++)
            {
                orderedMissions.Add(missions[missionIndex]);
            }

            return orderedMissions.AsReadOnly();
        }

        private static IReadOnlyDictionary<int, MissionDefinition> BuildCatalog()
        {
            var missions = new Dictionary<int, MissionDefinition>(MaximumMissionNumber);

            RegisterMission(missions, new MissionDefinition
            {
                MissionNumber = Mission01Number,
                ObjectiveCardCount = OneObjectiveCount,
                Tokens = Array.Empty<ObjectiveTokenType>(),
                CommunicationRule = CommunicationRuleType.Standard,
                SpecialRule = SpecialMissionRuleType.None,
                Description = Mission01Description
            });
            RegisterMission(missions, new MissionDefinition
            {
                MissionNumber = Mission02Number,
                ObjectiveCardCount = TwoObjectivesCount,
                Tokens = Array.Empty<ObjectiveTokenType>(),
                CommunicationRule = CommunicationRuleType.Standard,
                SpecialRule = SpecialMissionRuleType.None,
                Description = Mission02Description
            });
            RegisterMission(missions, new MissionDefinition
            {
                MissionNumber = Mission03Number,
                ObjectiveCardCount = TwoObjectivesCount,
                Tokens = Array.AsReadOnly(new[] { ObjectiveTokenType.OrderOne, ObjectiveTokenType.OrderTwo }),
                CommunicationRule = CommunicationRuleType.Standard,
                SpecialRule = SpecialMissionRuleType.None,
                Description = Mission03Description
            });
            RegisterMission(missions, new MissionDefinition
            {
                MissionNumber = Mission04Number,
                ObjectiveCardCount = ThreeObjectivesCount,
                Tokens = Array.Empty<ObjectiveTokenType>(),
                CommunicationRule = CommunicationRuleType.Standard,
                SpecialRule = SpecialMissionRuleType.None,
                Description = Mission04Description
            });
            RegisterMission(missions, new MissionDefinition
            {
                MissionNumber = Mission05Number,
                ObjectiveCardCount = ZeroObjectivesCount,
                Tokens = Array.Empty<ObjectiveTokenType>(),
                CommunicationRule = CommunicationRuleType.Standard,
                SpecialRule = SpecialMissionRuleType.M05_OnePlayerWinsNoTricks,
                Description = Mission05Description
            });
            RegisterMission(missions, new MissionDefinition
            {
                MissionNumber = Mission06Number,
                ObjectiveCardCount = ThreeObjectivesCount,
                Tokens = Array.AsReadOnly(new[] { ObjectiveTokenType.ArrowOne, ObjectiveTokenType.ArrowTwo }),
                CommunicationRule = CommunicationRuleType.Interference,
                SpecialRule = SpecialMissionRuleType.None,
                Description = Mission06Description
            });
            RegisterMission(missions, new MissionDefinition
            {
                MissionNumber = Mission07Number,
                ObjectiveCardCount = ThreeObjectivesCount,
                Tokens = Array.AsReadOnly(new[] { ObjectiveTokenType.Omega }),
                CommunicationRule = CommunicationRuleType.Standard,
                SpecialRule = SpecialMissionRuleType.None,
                Description = Mission07Description
            });
            RegisterMission(missions, new MissionDefinition
            {
                MissionNumber = Mission08Number,
                ObjectiveCardCount = ThreeObjectivesCount,
                Tokens = Array.AsReadOnly(new[]
                {
                    ObjectiveTokenType.OrderOne,
                    ObjectiveTokenType.OrderTwo,
                    ObjectiveTokenType.OrderThree
                }),
                CommunicationRule = CommunicationRuleType.Standard,
                SpecialRule = SpecialMissionRuleType.None,
                Description = Mission08Description
            });
            RegisterMission(missions, new MissionDefinition
            {
                MissionNumber = Mission09Number,
                ObjectiveCardCount = ZeroObjectivesCount,
                Tokens = Array.Empty<ObjectiveTokenType>(),
                CommunicationRule = CommunicationRuleType.Standard,
                SpecialRule = SpecialMissionRuleType.M09_WinTrickWithNumberOne,
                Description = Mission09Description
            });
            RegisterMission(missions, new MissionDefinition
            {
                MissionNumber = Mission10Number,
                ObjectiveCardCount = FourObjectivesCount,
                Tokens = Array.Empty<ObjectiveTokenType>(),
                CommunicationRule = CommunicationRuleType.Standard,
                SpecialRule = SpecialMissionRuleType.None,
                Description = Mission10Description
            });
            RegisterMission(missions, new MissionDefinition
            {
                MissionNumber = Mission11Number,
                ObjectiveCardCount = FourObjectivesCount,
                Tokens = Array.AsReadOnly(new[] { ObjectiveTokenType.OrderOne }),
                CommunicationRule = CommunicationRuleType.Standard,
                SpecialRule = SpecialMissionRuleType.M11_CaptainSilencesOnePlayer,
                Description = Mission11Description
            });
            RegisterMission(missions, new MissionDefinition
            {
                MissionNumber = Mission12Number,
                ObjectiveCardCount = FourObjectivesCount,
                Tokens = Array.AsReadOnly(new[] { ObjectiveTokenType.Omega }),
                CommunicationRule = CommunicationRuleType.Standard,
                SpecialRule = SpecialMissionRuleType.None,
                Description = Mission12Description
            });
            RegisterMission(missions, new MissionDefinition
            {
                MissionNumber = Mission13Number,
                ObjectiveCardCount = ZeroObjectivesCount,
                Tokens = Array.Empty<ObjectiveTokenType>(),
                CommunicationRule = CommunicationRuleType.Standard,
                SpecialRule = SpecialMissionRuleType.M13_WinTrickWithEverySpecialCard,
                Description = Mission13Description
            });
            RegisterMission(missions, new MissionDefinition
            {
                MissionNumber = Mission14Number,
                ObjectiveCardCount = FourObjectivesCount,
                Tokens = Array.AsReadOnly(new[]
                {
                    ObjectiveTokenType.ArrowOne,
                    ObjectiveTokenType.ArrowTwo,
                    ObjectiveTokenType.ArrowThree
                }),
                CommunicationRule = CommunicationRuleType.Interference,
                SpecialRule = SpecialMissionRuleType.None,
                Description = Mission14Description
            });
            RegisterMission(missions, new MissionDefinition
            {
                MissionNumber = Mission15Number,
                ObjectiveCardCount = FourObjectivesCount,
                Tokens = Array.AsReadOnly(new[]
                {
                    ObjectiveTokenType.OrderOne,
                    ObjectiveTokenType.OrderTwo,
                    ObjectiveTokenType.OrderThree,
                    ObjectiveTokenType.OrderFour
                }),
                CommunicationRule = CommunicationRuleType.Standard,
                SpecialRule = SpecialMissionRuleType.None,
                Description = Mission15Description
            });
            RegisterMission(missions, new MissionDefinition
            {
                MissionNumber = Mission16Number,
                ObjectiveCardCount = ZeroObjectivesCount,
                Tokens = Array.Empty<ObjectiveTokenType>(),
                CommunicationRule = CommunicationRuleType.Standard,
                SpecialRule = SpecialMissionRuleType.M16_NoTrickWonWithNumberNine,
                Description = Mission16Description
            });
            RegisterMission(missions, new MissionDefinition
            {
                MissionNumber = Mission17Number,
                ObjectiveCardCount = TwoObjectivesCount,
                Tokens = Array.Empty<ObjectiveTokenType>(),
                CommunicationRule = CommunicationRuleType.Standard,
                SpecialRule = SpecialMissionRuleType.M17_NoTrickWonWithNumberNine,
                Description = Mission17Description
            });
            RegisterMission(missions, new MissionDefinition
            {
                MissionNumber = Mission18Number,
                ObjectiveCardCount = FiveObjectivesCount,
                Tokens = Array.Empty<ObjectiveTokenType>(),
                CommunicationRule = CommunicationRuleType.DisruptionUntilTrick2,
                SpecialRule = SpecialMissionRuleType.None,
                Description = Mission18Description
            });
            RegisterMission(missions, new MissionDefinition
            {
                MissionNumber = Mission19Number,
                ObjectiveCardCount = FiveObjectivesCount,
                Tokens = Array.AsReadOnly(new[] { ObjectiveTokenType.OrderOne }),
                CommunicationRule = CommunicationRuleType.DisruptionUntilTrick3,
                SpecialRule = SpecialMissionRuleType.None,
                Description = Mission19Description
            });
            RegisterMission(missions, new MissionDefinition
            {
                MissionNumber = Mission20Number,
                ObjectiveCardCount = TwoObjectivesCount,
                Tokens = Array.Empty<ObjectiveTokenType>(),
                CommunicationRule = CommunicationRuleType.Standard,
                SpecialRule = SpecialMissionRuleType.M20_CaptainAssignsAllObjectivesToOnePlayer,
                Description = Mission20Description
            });
            RegisterMission(missions, new MissionDefinition
            {
                MissionNumber = Mission21Number,
                ObjectiveCardCount = FiveObjectivesCount,
                Tokens = Array.AsReadOnly(new[] { ObjectiveTokenType.OrderOne, ObjectiveTokenType.OrderTwo }),
                CommunicationRule = CommunicationRuleType.Standard,
                SpecialRule = SpecialMissionRuleType.None,
                Description = Mission21Description
            });
            RegisterMission(missions, new MissionDefinition
            {
                MissionNumber = Mission22Number,
                ObjectiveCardCount = FiveObjectivesCount,
                Tokens = Array.AsReadOnly(new[]
                {
                    ObjectiveTokenType.ArrowOne,
                    ObjectiveTokenType.ArrowTwo,
                    ObjectiveTokenType.ArrowThree,
                    ObjectiveTokenType.ArrowFour
                }),
                CommunicationRule = CommunicationRuleType.Standard,
                SpecialRule = SpecialMissionRuleType.None,
                Description = Mission22Description
            });
            RegisterMission(missions, new MissionDefinition
            {
                MissionNumber = Mission23Number,
                ObjectiveCardCount = FiveObjectivesCount,
                Tokens = Array.AsReadOnly(new[]
                {
                    ObjectiveTokenType.OrderOne,
                    ObjectiveTokenType.OrderTwo,
                    ObjectiveTokenType.OrderThree,
                    ObjectiveTokenType.OrderFour,
                    ObjectiveTokenType.OrderFive
                }),
                CommunicationRule = CommunicationRuleType.Standard,
                SpecialRule = SpecialMissionRuleType.None,
                Description = Mission23Description
            });
            RegisterMission(missions, new MissionDefinition
            {
                MissionNumber = Mission24Number,
                ObjectiveCardCount = SixObjectivesCount,
                Tokens = Array.Empty<ObjectiveTokenType>(),
                CommunicationRule = CommunicationRuleType.Standard,
                SpecialRule = SpecialMissionRuleType.None,
                Description = Mission24Description
            });
            RegisterMission(missions, new MissionDefinition
            {
                MissionNumber = Mission25Number,
                ObjectiveCardCount = SixObjectivesCount,
                Tokens = Array.AsReadOnly(new[] { ObjectiveTokenType.ArrowOne, ObjectiveTokenType.ArrowTwo }),
                CommunicationRule = CommunicationRuleType.Interference,
                SpecialRule = SpecialMissionRuleType.None,
                Description = Mission25Description
            });
            RegisterMission(missions, new MissionDefinition
            {
                MissionNumber = Mission26Number,
                ObjectiveCardCount = ZeroObjectivesCount,
                Tokens = Array.Empty<ObjectiveTokenType>(),
                CommunicationRule = CommunicationRuleType.Standard,
                SpecialRule = SpecialMissionRuleType.M26_TwoTricksWonWithNumberOne,
                Description = Mission26Description
            });
            RegisterMission(missions, new MissionDefinition
            {
                MissionNumber = Mission27Number,
                ObjectiveCardCount = ThreeObjectivesCount,
                Tokens = Array.Empty<ObjectiveTokenType>(),
                CommunicationRule = CommunicationRuleType.Standard,
                SpecialRule = SpecialMissionRuleType.M27_CaptainAssignsAllObjectivesToOnePlayer,
                Description = Mission27Description
            });
            RegisterMission(missions, new MissionDefinition
            {
                MissionNumber = Mission28Number,
                ObjectiveCardCount = SixObjectivesCount,
                Tokens = Array.AsReadOnly(new[] { ObjectiveTokenType.OrderOne, ObjectiveTokenType.Omega }),
                CommunicationRule = CommunicationRuleType.DisruptionUntilTrick3,
                SpecialRule = SpecialMissionRuleType.None,
                Description = Mission28Description
            });
            RegisterMission(missions, new MissionDefinition
            {
                MissionNumber = Mission29Number,
                ObjectiveCardCount = ZeroObjectivesCount,
                Tokens = Array.Empty<ObjectiveTokenType>(),
                CommunicationRule = CommunicationRuleType.Interference,
                SpecialRule = SpecialMissionRuleType.M29_MaxTrickDifferenceTwo,
                Description = Mission29Description
            });
            RegisterMission(missions, new MissionDefinition
            {
                MissionNumber = Mission30Number,
                ObjectiveCardCount = SixObjectivesCount,
                Tokens = Array.AsReadOnly(new[]
                {
                    ObjectiveTokenType.ArrowOne,
                    ObjectiveTokenType.ArrowTwo,
                    ObjectiveTokenType.ArrowThree
                }),
                CommunicationRule = CommunicationRuleType.Standard,
                SpecialRule = SpecialMissionRuleType.None,
                Description = Mission30Description
            });
            RegisterMission(missions, new MissionDefinition
            {
                MissionNumber = Mission31Number,
                ObjectiveCardCount = SixObjectivesCount,
                Tokens = Array.AsReadOnly(new[]
                {
                    ObjectiveTokenType.OrderOne,
                    ObjectiveTokenType.OrderTwo,
                    ObjectiveTokenType.OrderThree
                }),
                CommunicationRule = CommunicationRuleType.Standard,
                SpecialRule = SpecialMissionRuleType.None,
                Description = Mission31Description
            });
            RegisterMission(missions, new MissionDefinition
            {
                MissionNumber = Mission32Number,
                ObjectiveCardCount = SevenObjectivesCount,
                Tokens = Array.Empty<ObjectiveTokenType>(),
                CommunicationRule = CommunicationRuleType.Standard,
                SpecialRule = SpecialMissionRuleType.None,
                Description = Mission32Description
            });
            RegisterMission(missions, new MissionDefinition
            {
                MissionNumber = Mission33Number,
                ObjectiveCardCount = ZeroObjectivesCount,
                Tokens = Array.Empty<ObjectiveTokenType>(),
                CommunicationRule = CommunicationRuleType.Standard,
                SpecialRule = SpecialMissionRuleType.M33_SelectedPlayerWinsExactlyOneTrickWithoutSpecialCard,
                Description = Mission33Description
            });
            RegisterMission(missions, new MissionDefinition
            {
                MissionNumber = Mission34Number,
                ObjectiveCardCount = ZeroObjectivesCount,
                Tokens = Array.Empty<ObjectiveTokenType>(),
                CommunicationRule = CommunicationRuleType.Standard,
                SpecialRule = SpecialMissionRuleType.M34_CaptainWinsFirstAndLastTrickAndMaxDifferenceTwo,
                Description = Mission34Description
            });
            RegisterMission(missions, new MissionDefinition
            {
                MissionNumber = Mission35Number,
                ObjectiveCardCount = SevenObjectivesCount,
                Tokens = Array.AsReadOnly(new[]
                {
                    ObjectiveTokenType.ArrowOne,
                    ObjectiveTokenType.ArrowTwo,
                    ObjectiveTokenType.ArrowThree
                }),
                CommunicationRule = CommunicationRuleType.Standard,
                SpecialRule = SpecialMissionRuleType.None,
                Description = Mission35Description
            });
            RegisterMission(missions, new MissionDefinition
            {
                MissionNumber = Mission36Number,
                ObjectiveCardCount = SevenObjectivesCount,
                Tokens = Array.AsReadOnly(new[] { ObjectiveTokenType.OrderOne, ObjectiveTokenType.OrderTwo }),
                CommunicationRule = CommunicationRuleType.Standard,
                SpecialRule = SpecialMissionRuleType.None,
                Description = Mission36Description
            });
            RegisterMission(missions, new MissionDefinition
            {
                MissionNumber = Mission37Number,
                ObjectiveCardCount = FourObjectivesCount,
                Tokens = Array.Empty<ObjectiveTokenType>(),
                CommunicationRule = CommunicationRuleType.Standard,
                SpecialRule = SpecialMissionRuleType.None,
                Description = Mission37Description
            });
            RegisterMission(missions, new MissionDefinition
            {
                MissionNumber = Mission38Number,
                ObjectiveCardCount = EightObjectivesCount,
                Tokens = Array.Empty<ObjectiveTokenType>(),
                CommunicationRule = CommunicationRuleType.Standard,
                SpecialRule = SpecialMissionRuleType.None,
                Description = Mission38Description
            });
            RegisterMission(missions, new MissionDefinition
            {
                MissionNumber = Mission39Number,
                ObjectiveCardCount = EightObjectivesCount,
                Tokens = Array.AsReadOnly(new[]
                {
                    ObjectiveTokenType.ArrowOne,
                    ObjectiveTokenType.ArrowTwo,
                    ObjectiveTokenType.ArrowThree
                }),
                CommunicationRule = CommunicationRuleType.Standard,
                SpecialRule = SpecialMissionRuleType.None,
                Description = Mission39Description
            });
            RegisterMission(missions, new MissionDefinition
            {
                MissionNumber = Mission40Number,
                ObjectiveCardCount = EightObjectivesCount,
                Tokens = Array.AsReadOnly(new[]
                {
                    ObjectiveTokenType.OrderOne,
                    ObjectiveTokenType.OrderTwo,
                    ObjectiveTokenType.OrderThree
                }),
                CommunicationRule = CommunicationRuleType.Standard,
                SpecialRule = SpecialMissionRuleType.None,
                Description = Mission40Description
            });
            RegisterMission(missions, new MissionDefinition
            {
                MissionNumber = Mission41Number,
                ObjectiveCardCount = ZeroObjectivesCount,
                Tokens = Array.Empty<ObjectiveTokenType>(),
                CommunicationRule = CommunicationRuleType.Standard,
                SpecialRule = SpecialMissionRuleType.M41_SelectedPlayerWinsOnlyFirstAndLastTrickWithoutSpecialCard,
                Description = Mission41Description
            });
            RegisterMission(missions, new MissionDefinition
            {
                MissionNumber = Mission42Number,
                ObjectiveCardCount = NineObjectivesCount,
                Tokens = Array.Empty<ObjectiveTokenType>(),
                CommunicationRule = CommunicationRuleType.Standard,
                SpecialRule = SpecialMissionRuleType.None,
                Description = Mission42Description
            });
            RegisterMission(missions, new MissionDefinition
            {
                MissionNumber = Mission43Number,
                ObjectiveCardCount = NineObjectivesCount,
                Tokens = Array.Empty<ObjectiveTokenType>(),
                CommunicationRule = CommunicationRuleType.Standard,
                SpecialRule = SpecialMissionRuleType.None,
                Description = Mission43Description
            });
            RegisterMission(missions, new MissionDefinition
            {
                MissionNumber = Mission44Number,
                ObjectiveCardCount = ZeroObjectivesCount,
                Tokens = Array.Empty<ObjectiveTokenType>(),
                CommunicationRule = CommunicationRuleType.Standard,
                SpecialRule = SpecialMissionRuleType.M44_SpecialCardsWinTricksInAscendingOrder,
                Description = Mission44Description
            });
            RegisterMission(missions, new MissionDefinition
            {
                MissionNumber = Mission45Number,
                ObjectiveCardCount = NineObjectivesCount,
                Tokens = Array.AsReadOnly(new[]
                {
                    ObjectiveTokenType.ArrowOne,
                    ObjectiveTokenType.ArrowTwo,
                    ObjectiveTokenType.ArrowThree
                }),
                CommunicationRule = CommunicationRuleType.Standard,
                SpecialRule = SpecialMissionRuleType.None,
                Description = Mission45Description
            });
            RegisterMission(missions, new MissionDefinition
            {
                MissionNumber = Mission46Number,
                ObjectiveCardCount = ZeroObjectivesCount,
                Tokens = Array.Empty<ObjectiveTokenType>(),
                CommunicationRule = CommunicationRuleType.Standard,
                SpecialRule = SpecialMissionRuleType.M46_SeatLeftOfHeartNineWinsAllHearts,
                Description = Mission46Description
            });
            RegisterMission(missions, new MissionDefinition
            {
                MissionNumber = Mission47Number,
                ObjectiveCardCount = TenObjectivesCount,
                Tokens = Array.Empty<ObjectiveTokenType>(),
                CommunicationRule = CommunicationRuleType.Standard,
                SpecialRule = SpecialMissionRuleType.None,
                Description = Mission47Description
            });
            RegisterMission(missions, new MissionDefinition
            {
                MissionNumber = Mission48Number,
                ObjectiveCardCount = ThreeObjectivesCount,
                Tokens = Array.AsReadOnly(new[] { ObjectiveTokenType.Omega }),
                CommunicationRule = CommunicationRuleType.Standard,
                SpecialRule = SpecialMissionRuleType.M48_OmegaObjectiveCompletedInLastTrick,
                Description = Mission48Description
            });
            RegisterMission(missions, new MissionDefinition
            {
                MissionNumber = Mission49Number,
                ObjectiveCardCount = TenObjectivesCount,
                Tokens = Array.AsReadOnly(new[]
                {
                    ObjectiveTokenType.ArrowOne,
                    ObjectiveTokenType.ArrowTwo,
                    ObjectiveTokenType.ArrowThree
                }),
                CommunicationRule = CommunicationRuleType.Standard,
                SpecialRule = SpecialMissionRuleType.None,
                Description = Mission49Description
            });
            RegisterMission(missions, new MissionDefinition
            {
                MissionNumber = Mission50Number,
                ObjectiveCardCount = ZeroObjectivesCount,
                Tokens = Array.Empty<ObjectiveTokenType>(),
                CommunicationRule = CommunicationRuleType.Standard,
                SpecialRule = SpecialMissionRuleType.M50_SplitTrickWinsDistribution,
                Description = Mission50Description
            });

            return missions;
        }

        private static void RegisterMission(Dictionary<int, MissionDefinition> missions, MissionDefinition definition)
        {
            missions.Add(definition.MissionNumber, definition);
        }
    }
}
