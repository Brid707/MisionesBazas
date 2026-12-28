using System;
using System.Collections.Generic;
using System.Linq;
using Domain;
using NUnit.Framework;
using TrickTakingMissions.Rules.Enums;
using TrickTakingMissions.Rules.Models;
using TrickTakingMissions.Rules.Rules;

namespace Server.Domain.Tests.Match
{
    [TestFixture]
    public sealed class TestsMissionSpecialEvaluationRules
    {
        private const int Mission33 = 33;
        private const int Mission34 = 34;
        private const int Mission41 = 41;
        private const int Mission44 = 44;
        private const int Mission46 = 46;
        private const int Mission50 = 50;

        private const int ThreePlayers = LobbyRoomRules.MinimumPlayerLimit;
        private const int FourPlayers = LobbyRoomRules.MaximumPlayerLimit;
        private const int FirstTrickNumber = 1;
        private const int FourthTrickNumber = 4;
        private const int FifthTrickNumber = 5;
        private const int PenultimateFourPlayerTrick = 9;
        private const int LastFourPlayerTrick = 10;
        private const int PenultimateThreePlayerTrick = 12;
        private const int LastThreePlayerTrick = 13;

        private const byte SeatZero = 0;
        private const byte SeatOne = 1;
        private const byte SeatTwo = 2;
        private const byte SeatThree = 3;
        private const byte OutOfRangeSeat = 4;
        private const byte FirstPlayOrder = 0;
        private const byte SecondPlayOrder = 1;

        private const int DiamondFiveCardId = 5;
        private const int HeartThreeCardId = 21;
        private const int SpecialSpadeCardId = 37;
        private const int SpecialHeartCardId = 38;
        private const int SpecialClubCardId = 39;
        private const int SpecialDiamondCardId = 40;

        private const int ZeroCount = 0;
        private const int OneCount = 1;
        private const int TwoCount = 2;
        private const int ThreeCount = 3;
        private const int FourCount = 4;
        private const int EightHeartsCount = 8;
        private const int AllNineHeartsCount = 9;

        [Test]
        public void EvaluateCompletedTrick_Mission33RoleUnassigned_ReturnsRoleUnassignedFailure()
        {
            MissionEvaluationContext context = CreateThreePlayerContext(Mission33, FirstTrickNumber,
                CreatePlay(SeatZero, DiamondFiveCardId, FirstPlayOrder));

            MissionEvaluationResult result = MissionEvaluationPolicy.EvaluateCompletedTrick(context);

            Assert.That(result.FailureCode, Is.EqualTo(MissionEvaluationFailureCode.SingleTrickWinnerUnassigned));
        }

        [Test]
        public void EvaluateCompletedTrick_Mission33SelectedWinsWithSpecialCard_ReturnsWonWithSpecialFailure()
        {
            MissionRoleConfiguration roles = new MissionRoleConfiguration { SingleTrickWinnerSeat = SeatOne };
            MissionEvaluationContext context = CreateThreePlayerContext(Mission33, FirstTrickNumber, CreatePlay(SeatOne,
                SpecialSpadeCardId, FirstPlayOrder)) with
            {
                RoleConfig = roles,
                TotalTricksWonBySeat = CreateThreeSeatTricks(ZeroCount, OneCount, ZeroCount)
            };

            MissionEvaluationResult result = MissionEvaluationPolicy.EvaluateCompletedTrick(context);

            Assert.That(result.FailureCode,
                Is.EqualTo(MissionEvaluationFailureCode.SelectedParticipantWonWithSpecialCard));
        }

        [Test]
        public void EvaluateCompletedTrick_Mission33SelectedWinsMultipleTricks_ReturnsWonMultipleTricksFailure()
        {
            MissionRoleConfiguration roles = new MissionRoleConfiguration { SingleTrickWinnerSeat = SeatOne };
            MissionEvaluationContext context = CreateThreePlayerContext(Mission33, FifthTrickNumber, CreatePlay(SeatOne,
                DiamondFiveCardId, FirstPlayOrder)) with
            {
                RoleConfig = roles,
                TotalTricksWonBySeat = CreateThreeSeatTricks(OneCount, TwoCount, OneCount)
            };

            MissionEvaluationResult result = MissionEvaluationPolicy.EvaluateCompletedTrick(context);

            Assert.That(result.FailureCode,
                Is.EqualTo(MissionEvaluationFailureCode.SelectedParticipantWonMultipleTricks));
        }

        [Test]
        public void EvaluateCompletedTrick_Mission33SelectedZeroWinsAtLastTrick_ReturnsNotExactlyOneFailure()
        {
            MissionRoleConfiguration roles = new MissionRoleConfiguration { SingleTrickWinnerSeat = SeatOne };
            MissionEvaluationContext context = CreateThreePlayerContext(Mission33, LastThreePlayerTrick,
                CreatePlay(SeatZero, DiamondFiveCardId, FirstPlayOrder)) with
            {
                RoleConfig = roles,
                TotalTricksWonBySeat = CreateThreeSeatTricks(TwoCount, ZeroCount, TwoCount)
            };

            MissionEvaluationResult result = MissionEvaluationPolicy.EvaluateCompletedTrick(context);

            Assert.That(result.FailureCode,
                Is.EqualTo(MissionEvaluationFailureCode.SelectedParticipantDidNotWinExactlyOneTrick));
        }

        [Test]
        public void EvaluateCompletedTrick_Mission33SelectedExactlyOneNormalWinAtLastTrick_ReturnsSucceeded()
        {
            MissionRoleConfiguration roles = new MissionRoleConfiguration { SingleTrickWinnerSeat = SeatOne };
            MissionEvaluationContext context = CreateThreePlayerContext(Mission33, LastThreePlayerTrick,
                CreatePlay(SeatZero, DiamondFiveCardId, FirstPlayOrder)) with
            {
                RoleConfig = roles,
                TotalTricksWonBySeat = CreateThreeSeatTricks(TwoCount, OneCount, TwoCount)
            };

            MissionEvaluationResult result = MissionEvaluationPolicy.EvaluateCompletedTrick(context);

            Assert.That(result.OverallStatus, Is.EqualTo(MissionAttemptStatus.Succeeded));
        }

        [Test]
        public void EvaluateCompletedTrick_Mission34CaptainLosesFirstTrick_ReturnsCaptainFirstTrickFailure()
        {
            MissionEvaluationContext context = CreateThreePlayerContext(Mission34, FirstTrickNumber, CreatePlay(SeatOne,
                DiamondFiveCardId, FirstPlayOrder)) with
            {
                TotalTricksWonBySeat = CreateThreeSeatTricks(ZeroCount, OneCount, ZeroCount)
            };

            MissionEvaluationResult result = MissionEvaluationPolicy.EvaluateCompletedTrick(context);

            Assert.That(result.FailureCode, Is.EqualTo(MissionEvaluationFailureCode.CaptainDidNotWinFirstTrick));
        }

        [Test]
        public void EvaluateCompletedTrick_Mission34CaptainLosesLastTrick_ReturnsCaptainLastTrickFailure()
        {
            MissionEvaluationContext context = CreateThreePlayerContext(Mission34, LastThreePlayerTrick,
                CreatePlay(SeatOne, DiamondFiveCardId, FirstPlayOrder)) with
            {
                TotalTricksWonBySeat = CreateThreeSeatTricks(TwoCount, TwoCount, OneCount)
            };

            MissionEvaluationResult result = MissionEvaluationPolicy.EvaluateCompletedTrick(context);

            Assert.That(result.FailureCode, Is.EqualTo(MissionEvaluationFailureCode.CaptainDidNotWinLastTrick));
        }

        [Test]
        public void EvaluateCompletedTrick_Mission34TrickDifferenceExceedsTwo_ReturnsDifferenceFailure()
        {
            MissionEvaluationContext context = CreateThreePlayerContext(Mission34, FifthTrickNumber,
                CreatePlay(SeatZero, DiamondFiveCardId, FirstPlayOrder)) with
            {
                TotalTricksWonBySeat = CreateThreeSeatTricks(ThreeCount, OneCount, ZeroCount)
            };

            MissionEvaluationResult result = MissionEvaluationPolicy.EvaluateCompletedTrick(context);

            Assert.That(result.FailureCode, Is.EqualTo(MissionEvaluationFailureCode.WonTrickDifferenceExceeded));
        }

        [Test]
        public void EvaluateCompletedTrick_Mission34CaptainWinsLastTrickWithinDifference_ReturnsSucceeded()
        {
            MissionEvaluationContext context = CreateThreePlayerContext(Mission34, LastThreePlayerTrick,
                CreatePlay(SeatZero, DiamondFiveCardId, FirstPlayOrder)) with
            {
                TotalTricksWonBySeat = CreateThreeSeatTricks(TwoCount, OneCount, OneCount)
            };

            MissionEvaluationResult result = MissionEvaluationPolicy.EvaluateCompletedTrick(context);

            Assert.That(result.OverallStatus, Is.EqualTo(MissionAttemptStatus.Succeeded));
        }

        [Test]
        public void EvaluateCompletedTrick_Mission41RoleUnassigned_ReturnsRoleUnassignedFailure()
        {
            MissionEvaluationContext context = CreateThreePlayerContext(Mission41, FirstTrickNumber, CreatePlay(SeatOne,
                DiamondFiveCardId, FirstPlayOrder));

            MissionEvaluationResult result = MissionEvaluationPolicy.EvaluateCompletedTrick(context);

            Assert.That(result.FailureCode, Is.EqualTo(MissionEvaluationFailureCode.FirstAndLastWinnerUnassigned));
        }

        [Test]
        public void EvaluateCompletedTrick_Mission41WrongSeatWinsFirstTrick_ReturnsFirstTrickWrongWinnerFailure()
        {
            MissionRoleConfiguration roles = new MissionRoleConfiguration { FirstAndLastTrickWinnerSeat = SeatOne };
            MissionEvaluationContext context = CreateThreePlayerContext(Mission41, FirstTrickNumber,
                CreatePlay(SeatZero, DiamondFiveCardId, FirstPlayOrder)) with
            {
                RoleConfig = roles
            };

            MissionEvaluationResult result = MissionEvaluationPolicy.EvaluateCompletedTrick(context);

            Assert.That(result.FailureCode, Is.EqualTo(MissionEvaluationFailureCode.FirstTrickWonByWrongParticipant));
        }

        [Test]
        public void EvaluateCompletedTrick_Mission41SelectedWinsFirstTrickWithSpecial_ReturnsFirstTrickSpecialFailure()
        {
            MissionRoleConfiguration roles = new MissionRoleConfiguration { FirstAndLastTrickWinnerSeat = SeatOne };
            MissionEvaluationContext context = CreateThreePlayerContext(Mission41, FirstTrickNumber, CreatePlay(SeatOne,
                SpecialSpadeCardId, FirstPlayOrder)) with
            {
                RoleConfig = roles
            };

            MissionEvaluationResult result = MissionEvaluationPolicy.EvaluateCompletedTrick(context);

            Assert.That(result.FailureCode, Is.EqualTo(MissionEvaluationFailureCode.FirstTrickWonWithSpecialCard));
        }

        [Test]
        public void EvaluateCompletedTrick_Mission41SelectedWinsIntermediateTrick_ReturnsIntermediateTrickFailure()
        {
            MissionRoleConfiguration roles = new MissionRoleConfiguration { FirstAndLastTrickWinnerSeat = SeatOne };
            MissionEvaluationContext context = CreateThreePlayerContext(Mission41, FifthTrickNumber, CreatePlay(SeatOne,
                DiamondFiveCardId, FirstPlayOrder)) with
            {
                RoleConfig = roles
            };

            MissionEvaluationResult result = MissionEvaluationPolicy.EvaluateCompletedTrick(context);

            Assert.That(result.FailureCode,
                Is.EqualTo(MissionEvaluationFailureCode.IntermediateTrickWonBySelectedParticipant));
        }

        [Test]
        public void EvaluateCompletedTrick_Mission41WrongSeatWinsLastTrick_ReturnsLastTrickWrongWinnerFailure()
        {
            MissionRoleConfiguration roles = new MissionRoleConfiguration { FirstAndLastTrickWinnerSeat = SeatOne };
            MissionEvaluationContext context = CreateThreePlayerContext(Mission41, LastThreePlayerTrick,
                CreatePlay(SeatZero, DiamondFiveCardId, FirstPlayOrder)) with
            {
                RoleConfig = roles
            };

            MissionEvaluationResult result = MissionEvaluationPolicy.EvaluateCompletedTrick(context);

            Assert.That(result.FailureCode, Is.EqualTo(MissionEvaluationFailureCode.LastTrickWonByWrongParticipant));
        }

        [Test]
        public void EvaluateCompletedTrick_Mission41SelectedWinsLastTrickWithSpecial_ReturnsLastTrickSpecialFailure()
        {
            MissionRoleConfiguration roles = new MissionRoleConfiguration { FirstAndLastTrickWinnerSeat = SeatOne };
            MissionEvaluationContext context = CreateThreePlayerContext(Mission41, LastThreePlayerTrick,
                CreatePlay(SeatOne, SpecialSpadeCardId, FirstPlayOrder)) with
            {
                RoleConfig = roles
            };

            MissionEvaluationResult result = MissionEvaluationPolicy.EvaluateCompletedTrick(context);

            Assert.That(result.FailureCode, Is.EqualTo(MissionEvaluationFailureCode.LastTrickWonWithSpecialCard));
        }

        [Test]
        public void EvaluateCompletedTrick_Mission41SelectedWinsLastTrickWithNormalCard_ReturnsSucceeded()
        {
            MissionRoleConfiguration roles = new MissionRoleConfiguration { FirstAndLastTrickWinnerSeat = SeatOne };
            MissionEvaluationContext context = CreateThreePlayerContext(Mission41, LastThreePlayerTrick,
                CreatePlay(SeatOne, DiamondFiveCardId, FirstPlayOrder)) with
            {
                RoleConfig = roles
            };

            MissionEvaluationResult result = MissionEvaluationPolicy.EvaluateCompletedTrick(context);

            Assert.That(result.OverallStatus, Is.EqualTo(MissionAttemptStatus.Succeeded));
        }

        [Test]
        public void EvaluateCompletedTrick_Mission44SpecialCardOutOfAscendingOrder_ReturnsOrderViolatedFailure()
        {
            MissionEvaluationContext context = CreateThreePlayerContext(Mission44, FirstTrickNumber,
                CreatePlay(SeatZero, SpecialClubCardId, FirstPlayOrder)) with
            {
                SpecialCardsWonSoFar = Array.Empty<Card>()
            };

            MissionEvaluationResult result = MissionEvaluationPolicy.EvaluateCompletedTrick(context);

            Assert.That(result.FailureCode, Is.EqualTo(MissionEvaluationFailureCode.SpecialCardWinningOrderViolated));
        }

        [Test]
        public void EvaluateCompletedTrick_Mission44FourthSpecialInAscendingOrder_ReturnsSucceeded()
        {
            Card[] priorSpecials =
            {
                DeckRuleSet.GetCardById(SpecialDiamondCardId),
                DeckRuleSet.GetCardById(SpecialClubCardId),
                DeckRuleSet.GetCardById(SpecialHeartCardId)
            };
            MissionEvaluationContext context = CreateThreePlayerContext(Mission44, FifthTrickNumber,
                CreatePlay(SeatZero, SpecialSpadeCardId, FirstPlayOrder)) with
            {
                SpecialCardsWonSoFar = priorSpecials
            };

            MissionEvaluationResult result = MissionEvaluationPolicy.EvaluateCompletedTrick(context);

            Assert.That(result.OverallStatus, Is.EqualTo(MissionAttemptStatus.Succeeded));
        }

        [Test]
        public void EvaluateCompletedTrick_Mission44InsufficientRemainingTricks_ReturnsNotAllSpecialsFailure()
        {
            Card[] priorSpecials = { DeckRuleSet.GetCardById(SpecialDiamondCardId) };
            MissionEvaluationContext context = CreateThreePlayerContext(Mission44, PenultimateThreePlayerTrick,
                CreatePlay(SeatZero, DiamondFiveCardId, FirstPlayOrder)) with
            {
                SpecialCardsWonSoFar = priorSpecials
            };

            MissionEvaluationResult result = MissionEvaluationPolicy.EvaluateCompletedTrick(context);

            Assert.That(result.FailureCode,
                Is.EqualTo(MissionEvaluationFailureCode.SpecialCardsDidNotWinAllRequiredTricks));
        }

        [Test]
        public void EvaluateCompletedTrick_Mission46HeartNineOwnerUnidentified_ReturnsUnidentifiedFailure()
        {
            MissionEvaluationContext context = CreateThreePlayerContext(Mission46, FirstTrickNumber,
                CreatePlay(SeatZero, DiamondFiveCardId, FirstPlayOrder)) with
            {
                HeartNineOwnerSeat = null
            };

            MissionEvaluationResult result = MissionEvaluationPolicy.EvaluateCompletedTrick(context);

            Assert.That(result.FailureCode, Is.EqualTo(MissionEvaluationFailureCode.HeartNineOwnerUnidentified));
        }

        [Test]
        public void EvaluateCompletedTrick_Mission46HeartNineOwnerOutOfRange_ReturnsUnidentifiedFailure()
        {
            MissionEvaluationContext context = CreateThreePlayerContext(Mission46, FirstTrickNumber,
                CreatePlay(SeatZero, DiamondFiveCardId, FirstPlayOrder)) with
            {
                HeartNineOwnerSeat = OutOfRangeSeat
            };

            MissionEvaluationResult result = MissionEvaluationPolicy.EvaluateCompletedTrick(context);

            Assert.That(result.FailureCode, Is.EqualTo(MissionEvaluationFailureCode.HeartNineOwnerUnidentified));
        }

        [Test]
        public void EvaluateCompletedTrick_Mission46HeartCapturedByWrongSeat_ReturnsWrongParticipantFailure()
        {
            TrickCardPlay winningPlay = CreatePlay(SeatTwo, DiamondFiveCardId, FirstPlayOrder);
            TrickCardPlay heartPlay = CreatePlay(SeatOne, HeartThreeCardId, SecondPlayOrder);
            MissionEvaluationContext context = CreateThreePlayerContext(Mission46, FirstTrickNumber, winningPlay) with
            {
                CompletedTrickPlays = new[] { winningPlay, heartPlay },
                HeartNineOwnerSeat = SeatZero
            };

            MissionEvaluationResult result = MissionEvaluationPolicy.EvaluateCompletedTrick(context);

            Assert.That(result.FailureCode, Is.EqualTo(MissionEvaluationFailureCode.HeartCapturedByWrongParticipant));
        }

        [Test]
        public void EvaluateCompletedTrick_Mission46HeartsIncompleteAtLastTrick_ReturnsHeartsIncompleteFailure()
        {
            MissionEvaluationContext context = CreateThreePlayerContext(Mission46, LastThreePlayerTrick,
                CreatePlay(SeatOne, DiamondFiveCardId, FirstPlayOrder)) with
            {
                HeartNineOwnerSeat = SeatZero,
                CapturedHeartCardCount = EightHeartsCount
            };

            MissionEvaluationResult result = MissionEvaluationPolicy.EvaluateCompletedTrick(context);

            Assert.That(result.FailureCode, Is.EqualTo(MissionEvaluationFailureCode.HeartCardsNotAllCaptured));
        }

        [Test]
        public void EvaluateCompletedTrick_Mission46AllNineHeartsCapturedByTargetSeat_ReturnsSucceeded()
        {
            TrickCardPlay winningPlay = CreatePlay(SeatOne, HeartThreeCardId, FirstPlayOrder);
            MissionEvaluationContext context = CreateThreePlayerContext(Mission46, FifthTrickNumber, winningPlay) with
            {
                HeartNineOwnerSeat = SeatZero,
                CapturedHeartCardCount = AllNineHeartsCount
            };

            MissionEvaluationResult result = MissionEvaluationPolicy.EvaluateCompletedTrick(context);

            Assert.That(result.OverallStatus, Is.EqualTo(MissionAttemptStatus.Succeeded));
        }

        [Test]
        public void EvaluateCompletedTrick_Mission50RolesUnassigned_ReturnsDistributionUnassignedFailure()
        {
            MissionEvaluationContext context = CreateMission50Context(FirstTrickNumber, CreatePlay(SeatZero,
                DiamondFiveCardId, FirstPlayOrder), CreateFourSeatTricks(OneCount, ZeroCount, ZeroCount,
                ZeroCount)) with
            {
                RoleConfig = MissionRoleConfiguration.Default
            };

            MissionEvaluationResult result = MissionEvaluationPolicy.EvaluateCompletedTrick(context);

            Assert.That(result.FailureCode, Is.EqualTo(MissionEvaluationFailureCode.TrickDistributionUnassigned));
        }

        [Test]
        public void EvaluateCompletedTrick_Mission50FirstFourTricksWrongWinner_ReturnsInitialTricksFailure()
        {
            MissionEvaluationContext context = CreateMission50Context(FourthTrickNumber, CreatePlay(SeatTwo,
                DiamondFiveCardId, FirstPlayOrder), CreateFourSeatTricks(ThreeCount, ZeroCount, OneCount, ZeroCount));

            MissionEvaluationResult result = MissionEvaluationPolicy.EvaluateCompletedTrick(context);

            Assert.That(result.FailureCode,
                Is.EqualTo(MissionEvaluationFailureCode.InitialTricksWonByWrongParticipant));
        }

        [Test]
        public void EvaluateCompletedTrick_Mission50FirstFourWinnerWinsFifthTrick_ReturnsWonExtraFailure()
        {
            MissionEvaluationContext context = CreateMission50Context(FifthTrickNumber, CreatePlay(SeatZero,
                DiamondFiveCardId, FirstPlayOrder), CreateFourSeatTricks(FourCount, ZeroCount, ZeroCount, ZeroCount));

            MissionEvaluationResult result = MissionEvaluationPolicy.EvaluateCompletedTrick(context);

            Assert.That(result.FailureCode, Is.EqualTo(MissionEvaluationFailureCode.InitialTrickWinnerWonExtra));
        }

        [Test]
        public void EvaluateCompletedTrick_Mission50LastTrickWinnerWinsEarly_ReturnsFinalWinnerEarlyFailure()
        {
            MissionEvaluationContext context = CreateMission50Context(FifthTrickNumber, CreatePlay(SeatOne,
                DiamondFiveCardId, FirstPlayOrder), CreateFourSeatTricks(FourCount, OneCount, ZeroCount, ZeroCount));

            MissionEvaluationResult result = MissionEvaluationPolicy.EvaluateCompletedTrick(context);

            Assert.That(result.FailureCode, Is.EqualTo(MissionEvaluationFailureCode.FinalTrickWinnerWonEarly));
        }

        [Test]
        public void EvaluateCompletedTrick_Mission50LastTrickWrongWinner_ReturnsFinalTrickWrongWinnerFailure()
        {
            MissionEvaluationContext context = CreateMission50Context(LastFourPlayerTrick, CreatePlay(SeatTwo,
                DiamondFiveCardId, FirstPlayOrder), CreateFourSeatTricks(FourCount, ZeroCount, ThreeCount, ThreeCount));

            MissionEvaluationResult result = MissionEvaluationPolicy.EvaluateCompletedTrick(context);

            Assert.That(result.FailureCode, Is.EqualTo(MissionEvaluationFailureCode.FinalTrickWonByWrongParticipant));
        }

        [Test]
        public void EvaluateCompletedTrick_Mission50RemainingPlayerZeroTricksAtPenultimate_ReturnsRemainingFailure()
        {
            MissionEvaluationContext context = CreateMission50Context(PenultimateFourPlayerTrick, CreatePlay(SeatTwo,
                DiamondFiveCardId, FirstPlayOrder), CreateFourSeatTricks(FourCount, ZeroCount, FourCount, ZeroCount));

            MissionEvaluationResult result = MissionEvaluationPolicy.EvaluateCompletedTrick(context);

            Assert.That(result.FailureCode, Is.EqualTo(MissionEvaluationFailureCode.RemainingParticipantWonNoTrick));
        }

        [Test]
        public void EvaluateCompletedTrick_Mission50AllDistributionConditionsSatisfiedAtLastTrick_ReturnsSucceeded()
        {
            MissionEvaluationContext context = CreateMission50Context(LastFourPlayerTrick, CreatePlay(SeatOne,
                DiamondFiveCardId, FirstPlayOrder), CreateFourSeatTricks(FourCount, OneCount, ThreeCount, TwoCount));

            MissionEvaluationResult result = MissionEvaluationPolicy.EvaluateCompletedTrick(context);

            Assert.That(result.OverallStatus, Is.EqualTo(MissionAttemptStatus.Succeeded));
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

        private static Dictionary<int, int> CreateThreeSeatTricks(int seatZero, int seatOne, int seatTwo)
        {
            return new Dictionary<int, int>
            {
                [SeatZero] = seatZero,
                [SeatOne] = seatOne,
                [SeatTwo] = seatTwo
            };
        }

        private static Dictionary<int, int> CreateFourSeatTricks(params int[] trickCounts)
        {
            return Enumerable.Range(SeatZero, trickCounts.Length).ToDictionary(seat => seat, seat => trickCounts[seat]);
        }

        private static MissionRoleConfiguration CreateMission50Roles()
        {
            return new MissionRoleConfiguration
            {
                FirstFourTricksWinnerSeat = SeatZero,
                LastTrickWinnerSeat = SeatOne
            };
        }

        private static MissionEvaluationContext CreateThreePlayerContext(int missionNumber, int currentTrickNumber,
            TrickCardPlay winningPlay)
        {
            return new MissionEvaluationContext
            {
                Definition = MissionCatalog.GetMission(missionNumber),
                PlayerCount = ThreePlayers,
                CaptainSeat = SeatZero,
                CurrentTrickNumber = currentTrickNumber,
                TotalTricksInMission = LastThreePlayerTrick,
                WinningPlay = winningPlay,
                CompletedTrickPlays = new[] { winningPlay },
                CurrentObjectives = Array.Empty<MissionObjective>(),
                RoleConfig = null,
                TotalTricksWonBySeat = null
            };
        }

        private static MissionEvaluationContext CreateMission50Context(int currentTrickNumber,
            TrickCardPlay winningPlay, IReadOnlyDictionary<int, int> tricksBySeat)
        {
            return new MissionEvaluationContext
            {
                Definition = MissionCatalog.GetMission(Mission50),
                PlayerCount = FourPlayers,
                CaptainSeat = SeatZero,
                CurrentTrickNumber = currentTrickNumber,
                TotalTricksInMission = LastFourPlayerTrick,
                WinningPlay = winningPlay,
                CompletedTrickPlays = new[] { winningPlay },
                CurrentObjectives = Array.Empty<MissionObjective>(),
                RoleConfig = CreateMission50Roles(),
                TotalTricksWonBySeat = tricksBySeat
            };
        }
    }
}
