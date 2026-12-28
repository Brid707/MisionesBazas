using System;
using System.Collections.Generic;
using NUnit.Framework;
using TrickTakingMissions.Rules.Enums;
using TrickTakingMissions.Rules.Models;
using TrickTakingMissions.Rules.Rules;

namespace Shared.Rules.Tests.Rules
{
    [TestFixture]
    public sealed class TestsTrickFollowSuitRules
    {
        private const int ZeroPlayers = 0;
        private const int TwoPlayers = 2;
        private const int ThreePlayers = 3;
        private const int FourPlayers = 4;
        private const int FivePlayers = 5;
        private const byte SeatZero = 0;
        private const byte SeatOne = 1;
        private const byte SeatTwo = 2;
        private const byte PlayOrderFirst = 0;
        private const byte PlayOrderSecond = 1;
        private const int DiamondOneCardId = 1;
        private const int DiamondTwoCardId = 2;
        private const int DiamondFiveCardId = 5;
        private const int DiamondSevenCardId = 7;
        private const int ClubOneCardId = 10;
        private const int ClubThreeCardId = 12;
        private const int HeartOneCardId = 19;
        private const int SpecialSpadeCardId = 37;
        private const int SpecialHeartCardId = 38;
        private const int SpecialDiamondCardId = 40;

        [Test]
        public void ValidatePlay_NullContext_IsNotLegal()
        {
            TrickPlayValidationResult result = TrickFollowSuitRuleSet.ValidatePlay(null);

            Assert.That(result.IsLegal, Is.False);
        }

        [Test]
        public void ValidatePlay_NullContext_ReturnsInvalidPlayContext()
        {
            TrickPlayValidationResult result = TrickFollowSuitRuleSet.ValidatePlay(null);

            Assert.That(result.RejectionReason, Is.EqualTo(TrickPlayRejectionReason.InvalidPlayContext));
        }

        [Test]
        public void ValidatePlay_NullPlayerHand_ReturnsInvalidPlayContext()
        {
            TrickPlayContext context = new TrickPlayContextBuilder
            {
                PlayerHandCards = null,
                CurrentTrickPlayedCards = Array.Empty<TrickCardPlay>(),
                CandidateCard = DeckRuleSet.GetCardById(DiamondOneCardId)
            }.Build();

            TrickPlayValidationResult result = TrickFollowSuitRuleSet.ValidatePlay(context);

            Assert.That(result.RejectionReason, Is.EqualTo(TrickPlayRejectionReason.InvalidPlayContext));
        }

        [Test]
        public void ValidatePlay_NullTrickPlayedCards_ReturnsInvalidPlayContext()
        {
            Card candidateCard = DeckRuleSet.GetCardById(DiamondOneCardId);
            TrickPlayContext context = new TrickPlayContextBuilder
            {
                PlayerHandCards = new[] { candidateCard },
                CurrentTrickPlayedCards = null,
                CandidateCard = candidateCard
            }.Build();

            TrickPlayValidationResult result = TrickFollowSuitRuleSet.ValidatePlay(context);

            Assert.That(result.RejectionReason, Is.EqualTo(TrickPlayRejectionReason.InvalidPlayContext));
        }

        [Test]
        public void ValidatePlay_NullCandidateCard_ReturnsInvalidPlayContext()
        {
            TrickPlayContext context = new TrickPlayContextBuilder
            {
                PlayerHandCards = new[] { DeckRuleSet.GetCardById(DiamondOneCardId) },
                CurrentTrickPlayedCards = Array.Empty<TrickCardPlay>(),
                CandidateCard = null
            }.Build();

            TrickPlayValidationResult result = TrickFollowSuitRuleSet.ValidatePlay(context);

            Assert.That(result.RejectionReason, Is.EqualTo(TrickPlayRejectionReason.InvalidPlayContext));
        }

        [TestCase(ZeroPlayers)]
        [TestCase(TwoPlayers)]
        [TestCase(FivePlayers)]
        public void ValidatePlay_UnsupportedPlayerCount_ReturnsInvalidPlayContext(int playerCount)
        {
            Card candidateCard = DeckRuleSet.GetCardById(DiamondOneCardId);
            TrickPlayContext context = new TrickPlayContextBuilder
            {
                PlayerCount = playerCount,
                PlayerHandCards = new[] { candidateCard },
                CurrentTrickPlayedCards = Array.Empty<TrickCardPlay>(),
                CandidateCard = candidateCard
            }.Build();

            TrickPlayValidationResult result = TrickFollowSuitRuleSet.ValidatePlay(context);

            Assert.That(result.RejectionReason, Is.EqualTo(TrickPlayRejectionReason.InvalidPlayContext));
        }

        [TestCase(ThreePlayers)]
        [TestCase(FourPlayers)]
        public void ValidatePlay_TrickAlreadyCompleted_ReturnsTrickAlreadyCompleted(int playerCount)
        {
            Card candidateCard = DeckRuleSet.GetCardById(DiamondFiveCardId);
            TrickCardPlay[] completedTrickPlays = CreateSequentialPlays(playerCount);
            TrickPlayContext context = new TrickPlayContextBuilder
            {
                PlayerCount = playerCount,
                PlayerHandCards = new[] { candidateCard },
                CurrentTrickPlayedCards = completedTrickPlays,
                CandidateCard = candidateCard
            }.Build();

            TrickPlayValidationResult result = TrickFollowSuitRuleSet.ValidatePlay(context);

            Assert.That(result.RejectionReason, Is.EqualTo(TrickPlayRejectionReason.TrickAlreadyCompleted));
        }

        [Test]
        public void ValidatePlay_DifferentTurnSeat_ReturnsNotPlayerTurn()
        {
            Card candidateCard = DeckRuleSet.GetCardById(DiamondOneCardId);
            TrickPlayContext context = new TrickPlayContextBuilder
            {
                PlayerSeat = SeatOne,
                CurrentTurnSeat = SeatTwo,
                PlayerHandCards = new[] { candidateCard },
                CurrentTrickPlayedCards = Array.Empty<TrickCardPlay>(),
                CandidateCard = candidateCard
            }.Build();

            TrickPlayValidationResult result = TrickFollowSuitRuleSet.ValidatePlay(context);

            Assert.That(result.RejectionReason, Is.EqualTo(TrickPlayRejectionReason.NotPlayerTurn));
        }

        [Test]
        public void ValidatePlay_CandidateCardMissingFromHand_ReturnsCardNotInHand()
        {
            TrickPlayContext context = new TrickPlayContextBuilder
            {
                PlayerHandCards = new[]
                {
                    DeckRuleSet.GetCardById(DiamondOneCardId), DeckRuleSet.GetCardById(ClubOneCardId)
                },
                CurrentTrickPlayedCards = Array.Empty<TrickCardPlay>(),
                CandidateCard = DeckRuleSet.GetCardById(DiamondTwoCardId)
            }.Build();

            TrickPlayValidationResult result = TrickFollowSuitRuleSet.ValidatePlay(context);

            Assert.That(result.RejectionReason, Is.EqualTo(TrickPlayRejectionReason.CardNotInHand));
        }

        [TestCase(DiamondOneCardId)]
        [TestCase(SpecialSpadeCardId)]
        public void ValidatePlay_EmptyTrickWithCardInHand_IsLegal(int cardId)
        {
            Card candidateCard = DeckRuleSet.GetCardById(cardId);
            TrickPlayContext context = new TrickPlayContextBuilder
            {
                PlayerHandCards = new[] { candidateCard },
                CurrentTrickPlayedCards = Array.Empty<TrickCardPlay>(),
                CandidateCard = candidateCard
            }.Build();

            TrickPlayValidationResult result = TrickFollowSuitRuleSet.ValidatePlay(context);

            Assert.That(result.IsLegal, Is.True);
        }

        [Test]
        public void ValidatePlay_EmptyTrickWithCardInHand_ReturnsNoneRejectionReason()
        {
            Card candidateCard = DeckRuleSet.GetCardById(DiamondOneCardId);
            TrickPlayContext context = new TrickPlayContextBuilder
            {
                PlayerHandCards = new[] { candidateCard },
                CurrentTrickPlayedCards = Array.Empty<TrickCardPlay>(),
                CandidateCard = candidateCard
            }.Build();

            TrickPlayValidationResult result = TrickFollowSuitRuleSet.ValidatePlay(context);

            Assert.That(result.RejectionReason, Is.EqualTo(TrickPlayRejectionReason.None));
        }

        [Test]
        public void ValidatePlay_FollowingLeadSuit_IsLegal()
        {
            Card candidateCard = DeckRuleSet.GetCardById(DiamondTwoCardId);
            TrickPlayContext context = new TrickPlayContextBuilder
            {
                PlayerHandCards = new[] { candidateCard, DeckRuleSet.GetCardById(ClubOneCardId) },
                CurrentTrickPlayedCards = new[] { CreatePlay(SeatZero, DiamondFiveCardId, PlayOrderFirst) },
                CandidateCard = candidateCard
            }.Build();

            TrickPlayValidationResult result = TrickFollowSuitRuleSet.ValidatePlay(context);

            Assert.That(result.IsLegal, Is.True);
        }

        [Test]
        public void ValidatePlay_HoldingLeadSuitAndPlayingDifferentNormalSuit_IsNotLegal()
        {
            Card offSuitCard = DeckRuleSet.GetCardById(ClubOneCardId);
            TrickPlayContext context = new TrickPlayContextBuilder
            {
                PlayerHandCards = new[] { DeckRuleSet.GetCardById(DiamondTwoCardId), offSuitCard },
                CurrentTrickPlayedCards = new[] { CreatePlay(SeatZero, DiamondFiveCardId, PlayOrderFirst) },
                CandidateCard = offSuitCard
            }.Build();

            TrickPlayValidationResult result = TrickFollowSuitRuleSet.ValidatePlay(context);

            Assert.That(result.IsLegal, Is.False);
        }

        [Test]
        public void ValidatePlay_HoldingLeadSuitAndPlayingDifferentNormalSuit_ReturnsMustFollowLeadSuit()
        {
            Card offSuitCard = DeckRuleSet.GetCardById(ClubOneCardId);
            TrickPlayContext context = new TrickPlayContextBuilder
            {
                PlayerHandCards = new[] { DeckRuleSet.GetCardById(DiamondTwoCardId), offSuitCard },
                CurrentTrickPlayedCards = new[] { CreatePlay(SeatZero, DiamondFiveCardId, PlayOrderFirst) },
                CandidateCard = offSuitCard
            }.Build();

            TrickPlayValidationResult result = TrickFollowSuitRuleSet.ValidatePlay(context);

            Assert.That(result.RejectionReason, Is.EqualTo(TrickPlayRejectionReason.MustFollowLeadSuit));
        }

        [Test]
        public void ValidatePlay_HoldingLeadSuitAndPlayingSpecialCard_IsLegal()
        {
            Card specialCard = DeckRuleSet.GetCardById(SpecialSpadeCardId);
            TrickPlayContext context = new TrickPlayContextBuilder
            {
                PlayerHandCards = new[] { DeckRuleSet.GetCardById(DiamondTwoCardId), specialCard },
                CurrentTrickPlayedCards = new[] { CreatePlay(SeatZero, DiamondFiveCardId, PlayOrderFirst) },
                CandidateCard = specialCard
            }.Build();

            TrickPlayValidationResult result = TrickFollowSuitRuleSet.ValidatePlay(context);

            Assert.That(result.IsLegal, Is.True);
        }

        [Test]
        public void ValidatePlay_VoidInLeadSuitAndPlayingDifferentNormalSuit_IsLegal()
        {
            Card discardCard = DeckRuleSet.GetCardById(ClubOneCardId);
            TrickPlayContext context = new TrickPlayContextBuilder
            {
                PlayerHandCards = new[] { discardCard, DeckRuleSet.GetCardById(HeartOneCardId) },
                CurrentTrickPlayedCards = new[] { CreatePlay(SeatZero, DiamondFiveCardId, PlayOrderFirst) },
                CandidateCard = discardCard
            }.Build();

            TrickPlayValidationResult result = TrickFollowSuitRuleSet.ValidatePlay(context);

            Assert.That(result.IsLegal, Is.True);
        }

        [Test]
        public void ValidatePlay_SpecialLeadSuitWhileHoldingSpecialAndPlayingNormalCard_ReturnsMustFollowLeadSuit()
        {
            Card normalCard = DeckRuleSet.GetCardById(DiamondOneCardId);
            TrickPlayContext context = new TrickPlayContextBuilder
            {
                PlayerHandCards = new[] { normalCard, DeckRuleSet.GetCardById(SpecialHeartCardId) },
                CurrentTrickPlayedCards = new[] { CreatePlay(SeatZero, SpecialSpadeCardId, PlayOrderFirst) },
                CandidateCard = normalCard
            }.Build();

            TrickPlayValidationResult result = TrickFollowSuitRuleSet.ValidatePlay(context);

            Assert.That(result.RejectionReason, Is.EqualTo(TrickPlayRejectionReason.MustFollowLeadSuit));
        }

        [Test]
        public void ValidatePlay_SpecialLeadSuitWithoutSpecialInHand_AllowsNormalCard()
        {
            Card normalCard = DeckRuleSet.GetCardById(DiamondOneCardId);
            TrickPlayContext context = new TrickPlayContextBuilder
            {
                PlayerHandCards = new[] { normalCard, DeckRuleSet.GetCardById(ClubOneCardId) },
                CurrentTrickPlayedCards = new[] { CreatePlay(SeatZero, SpecialSpadeCardId, PlayOrderFirst) },
                CandidateCard = normalCard
            }.Build();

            TrickPlayValidationResult result = TrickFollowSuitRuleSet.ValidatePlay(context);

            Assert.That(result.IsLegal, Is.True);
        }

        [Test]
        public void ValidatePlay_UnorderedTrickPlays_FollowsSuitOfLowestPlayOrder()
        {
            Card clubCard = DeckRuleSet.GetCardById(ClubThreeCardId);
            TrickPlayContext context = new TrickPlayContextBuilder
            {
                PlayerCount = FourPlayers,
                PlayerHandCards = new[] { DeckRuleSet.GetCardById(DiamondTwoCardId), clubCard },
                CurrentTrickPlayedCards = new[]
                {
                    CreatePlay(SeatOne, ClubOneCardId, PlayOrderSecond),
                    CreatePlay(SeatZero, DiamondFiveCardId, PlayOrderFirst)
                },
                CandidateCard = clubCard
            }.Build();

            TrickPlayValidationResult result = TrickFollowSuitRuleSet.ValidatePlay(context);

            Assert.That(result.RejectionReason, Is.EqualTo(TrickPlayRejectionReason.MustFollowLeadSuit));
        }

        [Test]
        public void ValidatePlay_InvalidContextAndCompletedTrick_PrioritizesInvalidPlayContext()
        {
            TrickPlayContext context = new TrickPlayContextBuilder
            {
                PlayerCount = TwoPlayers,
                PlayerHandCards = new[] { DeckRuleSet.GetCardById(DiamondOneCardId) },
                CurrentTrickPlayedCards = CreateSequentialPlays(ThreePlayers),
                CandidateCard = DeckRuleSet.GetCardById(DiamondOneCardId)
            }.Build();

            TrickPlayValidationResult result = TrickFollowSuitRuleSet.ValidatePlay(context);

            Assert.That(result.RejectionReason, Is.EqualTo(TrickPlayRejectionReason.InvalidPlayContext));
        }

        [Test]
        public void ValidatePlay_CompletedTrickAndWrongTurn_PrioritizesTrickAlreadyCompleted()
        {
            TrickPlayContext context = new TrickPlayContextBuilder
            {
                PlayerSeat = SeatOne,
                CurrentTurnSeat = SeatTwo,
                PlayerCount = ThreePlayers,
                PlayerHandCards = new[] { DeckRuleSet.GetCardById(DiamondOneCardId) },
                CurrentTrickPlayedCards = CreateSequentialPlays(ThreePlayers),
                CandidateCard = DeckRuleSet.GetCardById(DiamondOneCardId)
            }.Build();

            TrickPlayValidationResult result = TrickFollowSuitRuleSet.ValidatePlay(context);

            Assert.That(result.RejectionReason, Is.EqualTo(TrickPlayRejectionReason.TrickAlreadyCompleted));
        }

        [Test]
        public void ValidatePlay_WrongTurnAndCardMissingFromHand_PrioritizesNotPlayerTurn()
        {
            TrickPlayContext context = new TrickPlayContextBuilder
            {
                PlayerSeat = SeatOne,
                CurrentTurnSeat = SeatTwo,
                PlayerHandCards = new[] { DeckRuleSet.GetCardById(DiamondOneCardId) },
                CurrentTrickPlayedCards = Array.Empty<TrickCardPlay>(),
                CandidateCard = DeckRuleSet.GetCardById(ClubOneCardId)
            }.Build();

            TrickPlayValidationResult result = TrickFollowSuitRuleSet.ValidatePlay(context);

            Assert.That(result.RejectionReason, Is.EqualTo(TrickPlayRejectionReason.NotPlayerTurn));
        }

        [Test]
        public void ValidatePlay_CardMissingFromHandAndOffSuit_PrioritizesCardNotInHand()
        {
            TrickPlayContext context = new TrickPlayContextBuilder
            {
                PlayerHandCards = new[] { DeckRuleSet.GetCardById(DiamondTwoCardId) },
                CurrentTrickPlayedCards = new[] { CreatePlay(SeatZero, DiamondFiveCardId, PlayOrderFirst) },
                CandidateCard = DeckRuleSet.GetCardById(ClubOneCardId)
            }.Build();

            TrickPlayValidationResult result = TrickFollowSuitRuleSet.ValidatePlay(context);

            Assert.That(result.RejectionReason, Is.EqualTo(TrickPlayRejectionReason.CardNotInHand));
        }

        [Test]
        public void GetPlayableCards_NullPlayerHand_ReturnsEmptyList()
        {
            IReadOnlyList<int> playableCards = TrickFollowSuitRuleSet.GetPlayableCards(null,
                Array.Empty<TrickCardPlay>());

            Assert.That(playableCards, Is.Empty);
        }

        [Test]
        public void GetPlayableCards_EmptyPlayerHand_ReturnsEmptyList()
        {
            IReadOnlyList<int> playableCards = TrickFollowSuitRuleSet.GetPlayableCards(Array.Empty<Card>(),
                Array.Empty<TrickCardPlay>());

            Assert.That(playableCards, Is.Empty);
        }

        [Test]
        public void GetPlayableCards_NullTrickPlayedCards_ReturnsAllHandCardIds()
        {
            Card[] handCards =
            {
                DeckRuleSet.GetCardById(DiamondTwoCardId), DeckRuleSet.GetCardById(ClubOneCardId),
                DeckRuleSet.GetCardById(SpecialSpadeCardId)
            };

            IReadOnlyList<int> playableCards = TrickFollowSuitRuleSet.GetPlayableCards(handCards, null);

            Assert.That(playableCards, Is.EqualTo(new[] { DiamondTwoCardId, ClubOneCardId, SpecialSpadeCardId }));
        }

        [Test]
        public void GetPlayableCards_EmptyTrickPlayedCards_ReturnsAllHandCardIds()
        {
            Card[] handCards =
            {
                DeckRuleSet.GetCardById(DiamondTwoCardId), DeckRuleSet.GetCardById(ClubOneCardId),
                DeckRuleSet.GetCardById(SpecialSpadeCardId)
            };

            IReadOnlyList<int> playableCards = TrickFollowSuitRuleSet.GetPlayableCards(handCards,
                Array.Empty<TrickCardPlay>());

            Assert.That(playableCards, Is.EqualTo(new[] { DiamondTwoCardId, ClubOneCardId, SpecialSpadeCardId }));
        }

        [Test]
        public void GetPlayableCards_HoldingLeadSuit_ReturnsLeadSuitAndSpecialCards()
        {
            Card[] handCards =
            {
                DeckRuleSet.GetCardById(DiamondTwoCardId), DeckRuleSet.GetCardById(ClubOneCardId),
                DeckRuleSet.GetCardById(DiamondSevenCardId), DeckRuleSet.GetCardById(SpecialHeartCardId)
            };
            TrickCardPlay[] trickPlays = { CreatePlay(SeatZero, DiamondFiveCardId, PlayOrderFirst) };

            IReadOnlyList<int> playableCards = TrickFollowSuitRuleSet.GetPlayableCards(handCards, trickPlays);

            Assert.That(playableCards, Is.EqualTo(new[] { DiamondTwoCardId, DiamondSevenCardId, SpecialHeartCardId }));
        }

        [Test]
        public void GetPlayableCards_VoidInLeadSuit_ReturnsAllHandCardIds()
        {
            Card[] handCards =
            {
                DeckRuleSet.GetCardById(ClubOneCardId), DeckRuleSet.GetCardById(HeartOneCardId),
                DeckRuleSet.GetCardById(SpecialSpadeCardId)
            };
            TrickCardPlay[] trickPlays = { CreatePlay(SeatZero, DiamondFiveCardId, PlayOrderFirst) };

            IReadOnlyList<int> playableCards = TrickFollowSuitRuleSet.GetPlayableCards(handCards, trickPlays);

            Assert.That(playableCards, Is.EqualTo(new[] { ClubOneCardId, HeartOneCardId, SpecialSpadeCardId }));
        }

        [Test]
        public void GetPlayableCards_SpecialLeadSuitWithSpecialInHand_ReturnsOnlySpecialCards()
        {
            Card[] handCards =
            {
                DeckRuleSet.GetCardById(DiamondTwoCardId), DeckRuleSet.GetCardById(SpecialHeartCardId),
                DeckRuleSet.GetCardById(SpecialDiamondCardId)
            };
            TrickCardPlay[] trickPlays = { CreatePlay(SeatZero, SpecialSpadeCardId, PlayOrderFirst) };

            IReadOnlyList<int> playableCards = TrickFollowSuitRuleSet.GetPlayableCards(handCards, trickPlays);

            Assert.That(playableCards, Is.EqualTo(new[] { SpecialHeartCardId, SpecialDiamondCardId }));
        }

        [Test]
        public void GetPlayableCards_UnorderedTrickPlays_FiltersUsingLowestPlayOrderSuit()
        {
            Card[] handCards =
            {
                DeckRuleSet.GetCardById(DiamondTwoCardId), DeckRuleSet.GetCardById(ClubThreeCardId),
                DeckRuleSet.GetCardById(SpecialSpadeCardId)
            };
            TrickCardPlay[] trickPlays =
            {
                CreatePlay(SeatOne, ClubOneCardId, PlayOrderSecond),
                CreatePlay(SeatZero, DiamondFiveCardId, PlayOrderFirst)
            };

            IReadOnlyList<int> playableCards = TrickFollowSuitRuleSet.GetPlayableCards(handCards, trickPlays);

            Assert.That(playableCards, Is.EqualTo(new[] { DiamondTwoCardId, SpecialSpadeCardId }));
        }

        private sealed class TrickPlayContextBuilder
        {
            public byte PlayerSeat { get; set; } = SeatOne;

            public byte CurrentTurnSeat { get; set; } = SeatOne;

            public int PlayerCount { get; set; } = ThreePlayers;

            public IReadOnlyList<Card> PlayerHandCards { get; set; }

            public IReadOnlyList<TrickCardPlay> CurrentTrickPlayedCards { get; set; }

            public Card CandidateCard { get; set; }

            public TrickPlayContext Build()
            {
                return new TrickPlayContext
                {
                    PlayerSeat = PlayerSeat,
                    CurrentTurnSeat = CurrentTurnSeat,
                    PlayerCount = PlayerCount,
                    PlayerHandCards = PlayerHandCards,
                    CurrentTrickPlayedCards = CurrentTrickPlayedCards,
                    CandidateCard = CandidateCard
                };
            }
        }

        private static TrickCardPlay CreatePlay(byte seat, int cardId, byte playOrder)
        {
            return new TrickCardPlay
            {
                Seat = seat, Card = DeckRuleSet.GetCardById(cardId), PlayOrder = playOrder
            };
        }

        private static TrickCardPlay[] CreateSequentialPlays(int playCount)
        {
            TrickCardPlay[] plays = new TrickCardPlay[playCount];
            for (int index = 0; index < playCount; index++)
            {
                plays[index] = CreatePlay((byte)index, DeckRuleSet.MinimumCardId + index, (byte)index);
            }

            return plays;
        }
    }
}
