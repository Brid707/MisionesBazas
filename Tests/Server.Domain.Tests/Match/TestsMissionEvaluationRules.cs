using System;
using System.Collections.Generic;
using Domain;
using NUnit.Framework;
using TrickTakingMissions.Rules.Enums;
using TrickTakingMissions.Rules.Models;
using TrickTakingMissions.Rules.Rules;

namespace Server.Domain.Tests
{
    [TestFixture]
    public sealed class TestsMissionEvaluationRules
    {
        private const int Mission01 = 1;
        private const int Mission05 = 5;
        private const int Mission09 = 9;
        private const int Mission11 = 11;
        private const int Mission13 = 13;
        private const int Mission16 = 16;
        private const int Mission17 = 17;
        private const int Mission20 = 20;
        private const int Mission26 = 26;
        private const int Mission27 = 27;
        private const int Mission29 = 29;
        private const int Mission48 = 48;

        private const int ThreePlayers = LobbyRoomRules.MinimumPlayerLimit;
        private const int FirstTrickNumber = 1;
        private const int PenultimateTrickNumber = 12;
        private const int LastTrickNumber = 13;
        private const int TotalTricksThreePlayers = 13;

        private const byte SeatZero = 0;
        private const byte SeatOne = 1;
        private const byte SeatTwo = 2;
        private const byte FirstPlayOrder = 0;
        private const byte SecondPlayOrder = 1;

        private const int FirstObjectiveIndex = 0;
        private const int DiamondOneCardId = 1;
        private const int DiamondTwoCardId = 2;
        private const int DiamondFiveCardId = 5;
        private const int DiamondNineCardId = 9;
        private const int ClubTwoCardId = 11;
        private const int SpecialSpadeCardId = 37;
        private const int SpecialHeartCardId = 38;
        private const int SpecialClubCardId = 39;
        private const int SpecialDiamondCardId = 40;

        private const int ZeroCount = 0;
        private const int OneCount = 1;
        private const int TwoCount = 2;
        private const int ThreeCount = 3;

        [TestCase(SeatZero, MissionAttemptStatus.Succeeded)]
        [TestCase(SeatOne, MissionAttemptStatus.Failed)]
        public void EvaluateCompletedTrick_ObjectiveWinner_ReturnsExpectedStatus(int assignedSeat,
            MissionAttemptStatus expectedStatus)
        {
            MissionEvaluationContext context = CreateObjectiveCaptureContext(assignedSeat);

            MissionEvaluationResult result = MissionEvaluationPolicy.EvaluateCompletedTrick(context);

            Assert.That(result.OverallStatus, Is.EqualTo(expectedStatus));
        }

        [TestCase(SeatZero)]
        [TestCase(SeatOne)]
        public void EvaluateCompletedTrick_ObjectiveWinner_PreservesInputObjectives(int assignedSeat)
        {
            MissionEvaluationContext context = CreateObjectiveCaptureContext(assignedSeat);

            MissionEvaluationPolicy.EvaluateCompletedTrick(context);

            Assert.That(context.CurrentObjectives[FirstObjectiveIndex].Status, Is.EqualTo(ObjectiveStatus.Pending));
        }

        [TestCase(ObjectiveTokenType.OrderOne, ObjectiveTokenType.OrderTwo,
            MissionEvaluationFailureCode.MultipleOrderedTokensInSameTrick)]
        [TestCase(ObjectiveTokenType.ArrowOne, ObjectiveTokenType.ArrowTwo,
            MissionEvaluationFailureCode.MultipleArrowTokensInSameTrick)]
        [TestCase(ObjectiveTokenType.Omega, ObjectiveTokenType.None,
            MissionEvaluationFailureCode.OmegaSimultaneousCompletion)]
        public void EvaluateCompletedTrick_ConflictingTokensInSameTrick_RejectsCompletion(
            ObjectiveTokenType firstToken, ObjectiveTokenType secondToken, MissionEvaluationFailureCode failureCode)
        {
            MissionEvaluationContext context = CreateConflictingTokensContext(firstToken, secondToken);

            MissionEvaluationResult result = MissionEvaluationPolicy.EvaluateCompletedTrick(context);

            Assert.That(result.FailureCode, Is.EqualTo(failureCode));
        }

        [TestCase(ObjectiveTokenType.OrderOne, ObjectiveTokenType.OrderTwo)]
        [TestCase(ObjectiveTokenType.ArrowOne, ObjectiveTokenType.ArrowTwo)]
        [TestCase(ObjectiveTokenType.Omega, ObjectiveTokenType.None)]
        public void EvaluateCompletedTrick_ConflictingTokensInSameTrick_FailsAttempt(ObjectiveTokenType firstToken,
            ObjectiveTokenType secondToken)
        {
            MissionEvaluationContext context = CreateConflictingTokensContext(firstToken, secondToken);

            MissionEvaluationResult result = MissionEvaluationPolicy.EvaluateCompletedTrick(context);

            Assert.That(result.OverallStatus, Is.EqualTo(MissionAttemptStatus.Failed));
        }

        [Test]
        public void EvaluateCompletedTrick_PendingObjectiveBeforeLastTrick_ReturnsInProgress()
        {
            MissionEvaluationContext context = CreateContext(Mission01, FirstTrickNumber, CreatePlay(SeatZero,
                DiamondFiveCardId, FirstPlayOrder), new[]
                {
                    new MissionObjective
                    {
                        CardId = DiamondOneCardId,
                        AssignedSeat = SeatZero
                    }
                });

            MissionEvaluationResult result = MissionEvaluationPolicy.EvaluateCompletedTrick(context);

            Assert.That(result.OverallStatus, Is.EqualTo(MissionAttemptStatus.InProgress));
        }

        [Test]
        public void EvaluateCompletedTrick_PendingObjectiveAtLastTrick_ReturnsIncompleteObjectivesFailure()
        {
            MissionEvaluationContext context = CreateContext(Mission01, LastTrickNumber, CreatePlay(SeatZero,
                DiamondFiveCardId, FirstPlayOrder), new[]
                {
                    new MissionObjective
                    {
                        CardId = DiamondOneCardId,
                        AssignedSeat = SeatZero
                    }
                });

            MissionEvaluationResult result = MissionEvaluationPolicy.EvaluateCompletedTrick(context);

            Assert.That(result.FailureCode, Is.EqualTo(MissionEvaluationFailureCode.ObjectivesIncompleteAtMissionEnd));
        }

        [Test]
        public void EvaluateCompletedTrick_PendingObjectiveAtLastTrick_MarksFirstPendingObjectiveFailed()
        {
            MissionEvaluationContext context = CreateContext(Mission01, LastTrickNumber, CreatePlay(SeatZero,
                DiamondFiveCardId, FirstPlayOrder), new[]
                {
                    new MissionObjective
                    {
                        CardId = DiamondOneCardId,
                        AssignedSeat = SeatZero
                    }
                });

            MissionEvaluationResult result = MissionEvaluationPolicy.EvaluateCompletedTrick(context);

            Assert.That(result.UpdatedObjectives[FirstObjectiveIndex].Status, Is.EqualTo(ObjectiveStatus.Failed));
        }

        [TestCase(Mission01)]
        [TestCase(Mission11)]
        [TestCase(Mission17)]
        [TestCase(Mission20)]
        [TestCase(Mission27)]
        public void EvaluateCompletedTrick_AllObjectivesCompletedEarlyNonOngoingRule_ReturnsSucceeded(int missionNumber)
        {
            MissionEvaluationContext context = CreateContext(missionNumber, FirstTrickNumber, CreatePlay(SeatZero,
                DiamondOneCardId, FirstPlayOrder), new[]
                {
                    new MissionObjective
                    {
                        CardId = DiamondOneCardId,
                        AssignedSeat = SeatZero
                    }
                });

            MissionEvaluationResult result = MissionEvaluationPolicy.EvaluateCompletedTrick(context);

            Assert.That(result.OverallStatus, Is.EqualTo(MissionAttemptStatus.Succeeded));
        }

        [Test]
        public void EvaluateCompletedTrick_Mission48PendingNonOmegaAtPenultimateTrick_ReturnsMission48Failure()
        {
            MissionObjective[] objectives =
            {
                new MissionObjective
                {
                    CardId = DiamondTwoCardId,
                    AssignedSeat = SeatZero
                },
                new MissionObjective
                {
                    CardId = ClubTwoCardId,
                    AssignedSeat = SeatZero,
                    Token = ObjectiveTokenType.Omega
                }
            };
            MissionEvaluationContext context = CreateContext(Mission48, PenultimateTrickNumber, CreatePlay(SeatZero,
                DiamondFiveCardId, FirstPlayOrder), objectives);

            MissionEvaluationResult result = MissionEvaluationPolicy.EvaluateCompletedTrick(context);

            Assert.That(result.FailureCode,
                Is.EqualTo(MissionEvaluationFailureCode.Mission48PendingNonOmegaBeforeLastTrick));
        }

        [Test]
        public void EvaluateCompletedTrick_Mission48OnlyOmegaPendingAtPenultimateTrick_ReturnsInProgress()
        {
            MissionObjective[] objectives =
            {
                new MissionObjective
                {
                    CardId = DiamondTwoCardId,
                    AssignedSeat = SeatZero,
                    Status = ObjectiveStatus.Completed
                },
                new MissionObjective
                {
                    CardId = ClubTwoCardId,
                    AssignedSeat = SeatZero,
                    Token = ObjectiveTokenType.Omega
                }
            };
            MissionEvaluationContext context = CreateContext(Mission48, PenultimateTrickNumber, CreatePlay(SeatZero,
                DiamondFiveCardId, FirstPlayOrder), objectives);

            MissionEvaluationResult result = MissionEvaluationPolicy.EvaluateCompletedTrick(context);

            Assert.That(result.OverallStatus, Is.EqualTo(MissionAttemptStatus.InProgress));
        }

        [Test]
        public void EvaluateCompletedTrick_Mission48OmegaCapturedInLastTrick_ReturnsSucceeded()
        {
            MissionObjective[] objectives =
            {
                new MissionObjective
                {
                    CardId = DiamondTwoCardId,
                    AssignedSeat = SeatZero,
                    Status = ObjectiveStatus.Completed
                },
                new MissionObjective
                {
                    CardId = ClubTwoCardId,
                    AssignedSeat = SeatZero,
                    Token = ObjectiveTokenType.Omega
                }
            };
            MissionEvaluationContext context = CreateContext(Mission48, LastTrickNumber, CreatePlay(SeatZero,
                ClubTwoCardId, FirstPlayOrder), objectives);

            MissionEvaluationResult result = MissionEvaluationPolicy.EvaluateCompletedTrick(context);

            Assert.That(result.OverallStatus, Is.EqualTo(MissionAttemptStatus.Succeeded));
        }

        [Test]
        public void EvaluateCompletedTrick_Mission05AllPlayersWonTrick_ReturnsAllParticipantsWonFailure()
        {
            Dictionary<int, int> tricksBySeat = CreateTricksBySeat(OneCount, OneCount, OneCount);
            MissionEvaluationContext context = CreateContext(Mission05, FirstTrickNumber, CreatePlay(SeatZero,
                DiamondFiveCardId, FirstPlayOrder), Array.Empty<MissionObjective>()) with
                { TotalTricksWonBySeat = tricksBySeat };

            MissionEvaluationResult result = MissionEvaluationPolicy.EvaluateCompletedTrick(context);

            Assert.That(result.FailureCode, Is.EqualTo(MissionEvaluationFailureCode.AllParticipantsWonAtLeastOneTrick));
        }

        [Test]
        public void EvaluateCompletedTrick_Mission05OnePlayerZeroTricksBeforeLastTrick_ReturnsInProgress()
        {
            Dictionary<int, int> tricksBySeat = CreateTricksBySeat(OneCount, OneCount, ZeroCount);
            MissionEvaluationContext context = CreateContext(Mission05, FirstTrickNumber, CreatePlay(SeatZero,
                DiamondFiveCardId, FirstPlayOrder), Array.Empty<MissionObjective>()) with
                { TotalTricksWonBySeat = tricksBySeat };

            MissionEvaluationResult result = MissionEvaluationPolicy.EvaluateCompletedTrick(context);

            Assert.That(result.OverallStatus, Is.EqualTo(MissionAttemptStatus.InProgress));
        }

        [Test]
        public void EvaluateCompletedTrick_Mission05OnePlayerZeroTricksAtLastTrick_ReturnsSucceeded()
        {
            Dictionary<int, int> tricksBySeat = CreateTricksBySeat(TwoCount, OneCount, ZeroCount);
            MissionEvaluationContext context = CreateContext(Mission05, LastTrickNumber, CreatePlay(SeatZero,
                DiamondFiveCardId, FirstPlayOrder), Array.Empty<MissionObjective>()) with
                { TotalTricksWonBySeat = tricksBySeat };

            MissionEvaluationResult result = MissionEvaluationPolicy.EvaluateCompletedTrick(context);

            Assert.That(result.OverallStatus, Is.EqualTo(MissionAttemptStatus.Succeeded));
        }

        [Test]
        public void EvaluateCompletedTrick_Mission09NormalOneWonBeforeLastTrick_ReturnsSucceeded()
        {
            MissionEvaluationContext context = CreateContext(Mission09, FirstTrickNumber, CreatePlay(SeatZero,
                DiamondOneCardId, FirstPlayOrder), Array.Empty<MissionObjective>()) with
                { TricksWonWithNormalOneCount = OneCount };

            MissionEvaluationResult result = MissionEvaluationPolicy.EvaluateCompletedTrick(context);

            Assert.That(result.OverallStatus, Is.EqualTo(MissionAttemptStatus.Succeeded));
        }

        [Test]
        public void EvaluateCompletedTrick_Mission09NoNormalOneWonBeforeLastTrick_ReturnsInProgress()
        {
            MissionEvaluationContext context = CreateContext(Mission09, FirstTrickNumber, CreatePlay(SeatZero,
                DiamondFiveCardId, FirstPlayOrder), Array.Empty<MissionObjective>()) with
                { TricksWonWithNormalOneCount = ZeroCount };

            MissionEvaluationResult result = MissionEvaluationPolicy.EvaluateCompletedTrick(context);

            Assert.That(result.OverallStatus, Is.EqualTo(MissionAttemptStatus.InProgress));
        }

        [Test]
        public void EvaluateCompletedTrick_Mission09NoNormalOneWonAtLastTrick_ReturnsNormalOneFailure()
        {
            MissionEvaluationContext context = CreateContext(Mission09, LastTrickNumber, CreatePlay(SeatZero,
                DiamondFiveCardId, FirstPlayOrder), Array.Empty<MissionObjective>()) with
                { TricksWonWithNormalOneCount = ZeroCount };

            MissionEvaluationResult result = MissionEvaluationPolicy.EvaluateCompletedTrick(context);

            Assert.That(result.FailureCode, Is.EqualTo(MissionEvaluationFailureCode.NormalOneDidNotWinTrick));
        }

        [Test]
        public void EvaluateCompletedTrick_Mission13SpecialCardLostTrick_ReturnsSpecialCardLostFailure()
        {
            TrickCardPlay winningPlay = CreatePlay(SeatZero, SpecialSpadeCardId, FirstPlayOrder);
            TrickCardPlay losingSpecial = CreatePlay(SeatOne, SpecialDiamondCardId, SecondPlayOrder);
            MissionEvaluationContext context = CreateContext(Mission13, FirstTrickNumber, winningPlay,
                Array.Empty<MissionObjective>(), new[] { winningPlay, losingSpecial });

            MissionEvaluationResult result = MissionEvaluationPolicy.EvaluateCompletedTrick(context);

            Assert.That(result.FailureCode, Is.EqualTo(MissionEvaluationFailureCode.SpecialCardLostTrick));
        }

        [Test]
        public void EvaluateCompletedTrick_Mission13AllFourSpecialCardsWon_ReturnsSucceeded()
        {
            Card[] priorSpecials =
            {
                DeckRuleSet.GetCardById(SpecialDiamondCardId),
                DeckRuleSet.GetCardById(SpecialClubCardId),
                DeckRuleSet.GetCardById(SpecialHeartCardId)
            };
            MissionEvaluationContext context = CreateContext(Mission13, PenultimateTrickNumber, CreatePlay(SeatZero,
                SpecialSpadeCardId, FirstPlayOrder), Array.Empty<MissionObjective>()) with
                { SpecialCardsWonSoFar = priorSpecials };

            MissionEvaluationResult result = MissionEvaluationPolicy.EvaluateCompletedTrick(context);

            Assert.That(result.OverallStatus, Is.EqualTo(MissionAttemptStatus.Succeeded));
        }

        [Test]
        public void EvaluateCompletedTrick_Mission13InsufficientTricksRemaining_ReturnsNotAllSpecialsFailure()
        {
            Card[] priorSpecials = { DeckRuleSet.GetCardById(SpecialDiamondCardId) };
            MissionEvaluationContext context = CreateContext(Mission13, PenultimateTrickNumber, CreatePlay(SeatZero,
                DiamondFiveCardId, FirstPlayOrder), Array.Empty<MissionObjective>()) with
                { SpecialCardsWonSoFar = priorSpecials };

            MissionEvaluationResult result = MissionEvaluationPolicy.EvaluateCompletedTrick(context);

            Assert.That(result.FailureCode,
                Is.EqualTo(MissionEvaluationFailureCode.SpecialCardsDidNotWinAllRequiredTricks));
        }

        [Test]
        public void EvaluateCompletedTrick_Mission13SufficientTricksRemaining_ReturnsInProgress()
        {
            Card[] priorSpecials = { DeckRuleSet.GetCardById(SpecialDiamondCardId) };
            MissionEvaluationContext context = CreateContext(Mission13, FirstTrickNumber, CreatePlay(SeatZero,
                DiamondFiveCardId, FirstPlayOrder), Array.Empty<MissionObjective>()) with
                { SpecialCardsWonSoFar = priorSpecials };

            MissionEvaluationResult result = MissionEvaluationPolicy.EvaluateCompletedTrick(context);

            Assert.That(result.OverallStatus, Is.EqualTo(MissionAttemptStatus.InProgress));
        }

        [TestCase(Mission16)]
        [TestCase(Mission17)]
        public void EvaluateCompletedTrick_NormalNineWinsTrick_ReturnsNormalNineFailure(int missionNumber)
        {
            MissionEvaluationContext context = CreateContext(missionNumber, FirstTrickNumber, CreatePlay(SeatZero,
                DiamondNineCardId, FirstPlayOrder), Array.Empty<MissionObjective>());

            MissionEvaluationResult result = MissionEvaluationPolicy.EvaluateCompletedTrick(context);

            Assert.That(result.FailureCode, Is.EqualTo(MissionEvaluationFailureCode.NormalNineWonTrick));
        }

        [Test]
        public void EvaluateCompletedTrick_Mission16NonNineWinsLastTrick_ReturnsSucceeded()
        {
            MissionEvaluationContext context = CreateContext(Mission16, LastTrickNumber, CreatePlay(SeatZero,
                SpecialSpadeCardId, FirstPlayOrder), Array.Empty<MissionObjective>());

            MissionEvaluationResult result = MissionEvaluationPolicy.EvaluateCompletedTrick(context);

            Assert.That(result.OverallStatus, Is.EqualTo(MissionAttemptStatus.Succeeded));
        }

        [Test]
        public void EvaluateCompletedTrick_Mission26TwoNormalOnesWon_ReturnsSucceeded()
        {
            MissionEvaluationContext context = CreateContext(Mission26, FirstTrickNumber, CreatePlay(SeatZero,
                DiamondOneCardId, FirstPlayOrder), Array.Empty<MissionObjective>()) with
                { TricksWonWithNormalOneCount = TwoCount };

            MissionEvaluationResult result = MissionEvaluationPolicy.EvaluateCompletedTrick(context);

            Assert.That(result.OverallStatus, Is.EqualTo(MissionAttemptStatus.Succeeded));
        }

        [Test]
        public void EvaluateCompletedTrick_Mission26InsufficientTricksRemaining_ReturnsInsufficientOnesFailure()
        {
            MissionEvaluationContext context = CreateContext(Mission26, PenultimateTrickNumber, CreatePlay(SeatZero,
                DiamondFiveCardId, FirstPlayOrder), Array.Empty<MissionObjective>()) with
                { TricksWonWithNormalOneCount = ZeroCount };

            MissionEvaluationResult result = MissionEvaluationPolicy.EvaluateCompletedTrick(context);

            Assert.That(result.FailureCode,
                Is.EqualTo(MissionEvaluationFailureCode.InsufficientNormalOneWinningTricks));
        }

        [Test]
        public void EvaluateCompletedTrick_Mission26OneNormalOneRemainingAtPenultimateTrick_ReturnsInProgress()
        {
            MissionEvaluationContext context = CreateContext(Mission26, PenultimateTrickNumber, CreatePlay(SeatZero,
                DiamondFiveCardId, FirstPlayOrder), Array.Empty<MissionObjective>()) with
                { TricksWonWithNormalOneCount = OneCount };

            MissionEvaluationResult result = MissionEvaluationPolicy.EvaluateCompletedTrick(context);

            Assert.That(result.OverallStatus, Is.EqualTo(MissionAttemptStatus.InProgress));
        }

        [Test]
        public void EvaluateCompletedTrick_Mission29TrickDifferenceExceedsTwo_ReturnsTrickDifferenceFailure()
        {
            Dictionary<int, int> tricksBySeat = CreateTricksBySeat(ThreeCount, OneCount, ZeroCount);
            MissionEvaluationContext context = CreateContext(Mission29, FirstTrickNumber, CreatePlay(SeatZero,
                DiamondFiveCardId, FirstPlayOrder), Array.Empty<MissionObjective>()) with
                { TotalTricksWonBySeat = tricksBySeat };

            MissionEvaluationResult result = MissionEvaluationPolicy.EvaluateCompletedTrick(context);

            Assert.That(result.FailureCode, Is.EqualTo(MissionEvaluationFailureCode.WonTrickDifferenceExceeded));
        }

        [Test]
        public void EvaluateCompletedTrick_Mission29TrickDifferenceWithinTwoAtLastTrick_ReturnsSucceeded()
        {
            Dictionary<int, int> tricksBySeat = CreateTricksBySeat(TwoCount, OneCount, ZeroCount);
            MissionEvaluationContext context = CreateContext(Mission29, LastTrickNumber, CreatePlay(SeatZero,
                DiamondFiveCardId, FirstPlayOrder), Array.Empty<MissionObjective>()) with
                { TotalTricksWonBySeat = tricksBySeat };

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

        private static Dictionary<int, int> CreateTricksBySeat(int seatZeroWins, int seatOneWins, int seatTwoWins)
        {
            return new Dictionary<int, int>
            {
                [SeatZero] = seatZeroWins,
                [SeatOne] = seatOneWins,
                [SeatTwo] = seatTwoWins
            };
        }

        private static MissionEvaluationContext CreateContext(int missionNumber, int currentTrickNumber,
            TrickCardPlay winningPlay, IReadOnlyList<MissionObjective> objectives,
            IReadOnlyList<TrickCardPlay> completedPlays = null)
        {
            return new MissionEvaluationContext
            {
                Definition = MissionCatalog.GetMission(missionNumber),
                PlayerCount = ThreePlayers,
                CurrentTrickNumber = currentTrickNumber,
                TotalTricksInMission = TotalTricksThreePlayers,
                WinningPlay = winningPlay,
                CompletedTrickPlays = completedPlays ?? new[] { winningPlay },
                CurrentObjectives = objectives
            };
        }

        private static MissionEvaluationContext CreateObjectiveCaptureContext(int assignedSeat)
        {
            TrickCardPlay winningPlay = CreatePlay(SeatZero, DiamondOneCardId, FirstPlayOrder);
            return CreateContext(Mission01, FirstTrickNumber, winningPlay, new[]
            {
                new MissionObjective
                {
                    CardId = DiamondOneCardId,
                    AssignedSeat = assignedSeat
                }
            });
        }

        private static MissionEvaluationContext CreateConflictingTokensContext(ObjectiveTokenType firstToken,
            ObjectiveTokenType secondToken)
        {
            TrickCardPlay firstPlay = CreatePlay(SeatZero, DiamondTwoCardId, FirstPlayOrder);
            TrickCardPlay secondPlay = CreatePlay(SeatOne, DiamondOneCardId, SecondPlayOrder);
            MissionObjective[] objectives =
            {
                new MissionObjective { CardId = DiamondTwoCardId, AssignedSeat = SeatZero, Token = firstToken },
                new MissionObjective { CardId = DiamondOneCardId, AssignedSeat = SeatZero, Token = secondToken }
            };
            return CreateContext(Mission01, FirstTrickNumber, firstPlay, objectives, new[] { firstPlay, secondPlay });
        }
    }
}
