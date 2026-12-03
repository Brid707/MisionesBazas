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
            TrickPlayValidationResult result = TrickFollowSuitRules.ValidatePlay(null);

            Assert.That(result.IsLegal, Is.False);
        }

        [Test]
        public void ValidatePlay_NullContext_ReturnsInvalidPlayContext()
        {
            TrickPlayValidationResult result = TrickFollowSuitRules.ValidatePlay(null);

            Assert.That(result.RejectionReason, Is.EqualTo(TrickPlayRejectionReason.InvalidPlayContext));
        }

        [Test]
        public void ValidatePlay_NullPlayerHand_ReturnsInvalidPlayContext()
        {
            TrickPlayContext context = CreateContext(
                playerHand: null,
                currentTrickPlayedCards: Array.Empty<TrickCardPlay>(),
                candidateCard: DeckRules.GetCardById(DiamondOneCardId));

            TrickPlayValidationResult result = TrickFollowSuitRules.ValidatePlay(context);

            Assert.That(result.RejectionReason, Is.EqualTo(TrickPlayRejectionReason.InvalidPlayContext));
        }

        [Test]
        public void ValidatePlay_NullTrickPlayedCards_ReturnsInvalidPlayContext()
        {
            Card candidateCard = DeckRules.GetCardById(DiamondOneCardId);
            TrickPlayContext context = CreateContext(
                playerHand: new[] { candidateCard },
                currentTrickPlayedCards: null,
                candidateCard: candidateCard);

            TrickPlayValidationResult result = TrickFollowSuitRules.ValidatePlay(context);

            Assert.That(result.RejectionReason, Is.EqualTo(TrickPlayRejectionReason.InvalidPlayContext));
        }

        [Test]
        public void ValidatePlay_NullCandidateCard_ReturnsInvalidPlayContext()
        {
            TrickPlayContext context = CreateContext(
                playerHand: new[] { DeckRules.GetCardById(DiamondOneCardId) },
                currentTrickPlayedCards: Array.Empty<TrickCardPlay>(),
                candidateCard: null);

            TrickPlayValidationResult result = TrickFollowSuitRules.ValidatePlay(context);

            Assert.That(result.RejectionReason, Is.EqualTo(TrickPlayRejectionReason.InvalidPlayContext));
        }

        [TestCase(ZeroPlayers)]
        [TestCase(TwoPlayers)]
        [TestCase(FivePlayers)]
        public void ValidatePlay_UnsupportedPlayerCount_ReturnsInvalidPlayContext(int playerCount)
        {
            Card candidateCard = DeckRules.GetCardById(DiamondOneCardId);
            TrickPlayContext context = CreateContext(
                playerCount: playerCount,
                playerHand: new[] { candidateCard },
                currentTrickPlayedCards: Array.Empty<TrickCardPlay>(),
                candidateCard: candidateCard);

            TrickPlayValidationResult result = TrickFollowSuitRules.ValidatePlay(context);

            Assert.That(result.RejectionReason, Is.EqualTo(TrickPlayRejectionReason.InvalidPlayContext));
        }

        [TestCase(ThreePlayers)]
        [TestCase(FourPlayers)]
        public void ValidatePlay_TrickAlreadyCompleted_ReturnsTrickAlreadyCompleted(int playerCount)
        {
            Card candidateCard = DeckRules.GetCardById(DiamondFiveCardId);
            TrickCardPlay[] completedTrick = CreateSequentialPlays(playerCount);
            TrickPlayContext context = CreateContext(
                playerCount: playerCount,
                playerHand: new[] { candidateCard },
                currentTrickPlayedCards: completedTrick,
                candidateCard: candidateCard);

            TrickPlayValidationResult result = TrickFollowSuitRules.ValidatePlay(context);

            Assert.That(result.RejectionReason, Is.EqualTo(TrickPlayRejectionReason.TrickAlreadyCompleted));
        }

        [Test]
        public void ValidatePlay_DifferentTurnSeat_ReturnsNotPlayerTurn()
        {
            Card candidateCard = DeckRules.GetCardById(DiamondOneCardId);
            TrickPlayContext context = CreateContext(
                playerSeat: SeatOne,
                currentTurnSeat: SeatTwo,
                playerHand: new[] { candidateCard },
                currentTrickPlayedCards: Array.Empty<TrickCardPlay>(),
                candidateCard: candidateCard);

            TrickPlayValidationResult result = TrickFollowSuitRules.ValidatePlay(context);

            Assert.That(result.RejectionReason, Is.EqualTo(TrickPlayRejectionReason.NotPlayerTurn));
        }

        [Test]
        public void ValidatePlay_CandidateCardMissingFromHand_ReturnsCardNotInHand()
        {
            TrickPlayContext context = CreateContext(
                playerHand: new[]
                {
                    DeckRules.GetCardById(DiamondOneCardId),
                    DeckRules.GetCardById(ClubOneCardId)
                },
                currentTrickPlayedCards: Array.Empty<TrickCardPlay>(),
                candidateCard: DeckRules.GetCardById(DiamondTwoCardId));

            TrickPlayValidationResult result = TrickFollowSuitRules.ValidatePlay(context);

            Assert.That(result.RejectionReason, Is.EqualTo(TrickPlayRejectionReason.CardNotInHand));
        }

        [TestCase(DiamondOneCardId)]
        [TestCase(SpecialSpadeCardId)]
        public void ValidatePlay_EmptyTrickWithCardInHand_IsLegal(int cardId)
        {
            Card candidateCard = DeckRules.GetCardById(cardId);
            TrickPlayContext context = CreateContext(
                playerHand: new[] { candidateCard },
                currentTrickPlayedCards: Array.Empty<TrickCardPlay>(),
                candidateCard: candidateCard);

            TrickPlayValidationResult result = TrickFollowSuitRules.ValidatePlay(context);

            Assert.That(result.IsLegal, Is.True);
        }

        [Test]
        public void ValidatePlay_EmptyTrickWithCardInHand_ReturnsNoneRejectionReason()
        {
            Card candidateCard = DeckRules.GetCardById(DiamondOneCardId);
            TrickPlayContext context = CreateContext(
                playerHand: new[] { candidateCard },
                currentTrickPlayedCards: Array.Empty<TrickCardPlay>(),
                candidateCard: candidateCard);

            TrickPlayValidationResult result = TrickFollowSuitRules.ValidatePlay(context);

            Assert.That(result.RejectionReason, Is.EqualTo(TrickPlayRejectionReason.None));
        }

        [Test]
        public void ValidatePlay_FollowingLeadSuit_IsLegal()
        {
            Card candidateCard = DeckRules.GetCardById(DiamondTwoCardId);
            TrickPlayContext context = CreateContext(
                playerHand: new[] { candidateCard, DeckRules.GetCardById(ClubOneCardId) },
                currentTrickPlayedCards: new[] { CreatePlay(SeatZero, DiamondFiveCardId, PlayOrderFirst) },
                candidateCard: candidateCard);

            TrickPlayValidationResult result = TrickFollowSuitRules.ValidatePlay(context);

            Assert.That(result.IsLegal, Is.True);
        }

        [Test]
        public void ValidatePlay_HoldingLeadSuitAndPlayingDifferentNormalSuit_IsNotLegal()
        {
            Card offSuitCard = DeckRules.GetCardById(ClubOneCardId);
            TrickPlayContext context = CreateContext(
                playerHand: new[] { DeckRules.GetCardById(DiamondTwoCardId), offSuitCard },
                currentTrickPlayedCards: new[] { CreatePlay(SeatZero, DiamondFiveCardId, PlayOrderFirst) },
                candidateCard: offSuitCard);

            TrickPlayValidationResult result = TrickFollowSuitRules.ValidatePlay(context);

            Assert.That(result.IsLegal, Is.False);
        }

        [Test]
        public void ValidatePlay_HoldingLeadSuitAndPlayingDifferentNormalSuit_ReturnsMustFollowLeadSuit()
        {
            Card offSuitCard = DeckRules.GetCardById(ClubOneCardId);
            TrickPlayContext context = CreateContext(
                playerHand: new[] { DeckRules.GetCardById(DiamondTwoCardId), offSuitCard },
                currentTrickPlayedCards: new[] { CreatePlay(SeatZero, DiamondFiveCardId, PlayOrderFirst) },
                candidateCard: offSuitCard);

            TrickPlayValidationResult result = TrickFollowSuitRules.ValidatePlay(context);

            Assert.That(result.RejectionReason, Is.EqualTo(TrickPlayRejectionReason.MustFollowLeadSuit));
        }

        [Test]
        public void ValidatePlay_HoldingLeadSuitAndPlayingSpecialCard_IsLegal()
        {
            Card specialCard = DeckRules.GetCardById(SpecialSpadeCardId);
            TrickPlayContext context = CreateContext(
                playerHand: new[] { DeckRules.GetCardById(DiamondTwoCardId), specialCard },
                currentTrickPlayedCards: new[] { CreatePlay(SeatZero, DiamondFiveCardId, PlayOrderFirst) },
                candidateCard: specialCard);

            TrickPlayValidationResult result = TrickFollowSuitRules.ValidatePlay(context);

            Assert.That(result.IsLegal, Is.True);
        }

        [Test]
        public void ValidatePlay_VoidInLeadSuitAndPlayingDifferentNormalSuit_IsLegal()
        {
            Card discardCard = DeckRules.GetCardById(ClubOneCardId);
            TrickPlayContext context = CreateContext(
                playerHand: new[] { discardCard, DeckRules.GetCardById(HeartOneCardId) },
                currentTrickPlayedCards: new[] { CreatePlay(SeatZero, DiamondFiveCardId, PlayOrderFirst) },
                candidateCard: discardCard);

            TrickPlayValidationResult result = TrickFollowSuitRules.ValidatePlay(context);

            Assert.That(result.IsLegal, Is.True);
        }

        [Test]
        public void ValidatePlay_SpecialLeadSuitWhileHoldingSpecialAndPlayingNormalCard_ReturnsMustFollowLeadSuit()
        {
            Card normalCard = DeckRules.GetCardById(DiamondOneCardId);
            TrickPlayContext context = CreateContext(
                playerHand: new[] { normalCard, DeckRules.GetCardById(SpecialHeartCardId) },
                currentTrickPlayedCards: new[] { CreatePlay(SeatZero, SpecialSpadeCardId, PlayOrderFirst) },
                candidateCard: normalCard);

            TrickPlayValidationResult result = TrickFollowSuitRules.ValidatePlay(context);

            Assert.That(result.RejectionReason, Is.EqualTo(TrickPlayRejectionReason.MustFollowLeadSuit));
        }

        [Test]
        public void ValidatePlay_SpecialLeadSuitWithoutSpecialInHand_AllowsNormalCard()
        {
            Card normalCard = DeckRules.GetCardById(DiamondOneCardId);
            TrickPlayContext context = CreateContext(
                playerHand: new[] { normalCard, DeckRules.GetCardById(ClubOneCardId) },
                currentTrickPlayedCards: new[] { CreatePlay(SeatZero, SpecialSpadeCardId, PlayOrderFirst) },
                candidateCard: normalCard);

            TrickPlayValidationResult result = TrickFollowSuitRules.ValidatePlay(context);

            Assert.That(result.IsLegal, Is.True);
        }

        [Test]
        public void ValidatePlay_UnorderedTrickPlays_FollowsSuitOfLowestPlayOrder()
        {
            Card clubCard = DeckRules.GetCardById(ClubThreeCardId);
            TrickPlayContext context = CreateContext(
                playerCount: FourPlayers,
                playerHand: new[] { DeckRules.GetCardById(DiamondTwoCardId), clubCard },
                currentTrickPlayedCards: new[]
                {
                    CreatePlay(SeatOne, ClubOneCardId, PlayOrderSecond),
                    CreatePlay(SeatZero, DiamondFiveCardId, PlayOrderFirst)
                },
                candidateCard: clubCard);

            TrickPlayValidationResult result = TrickFollowSuitRules.ValidatePlay(context);

            Assert.That(result.RejectionReason, Is.EqualTo(TrickPlayRejectionReason.MustFollowLeadSuit));
        }

        [Test]
        public void ValidatePlay_InvalidContextAndCompletedTrick_PrioritizesInvalidPlayContext()
        {
            TrickPlayContext context = CreateContext(
                playerCount: TwoPlayers,
                playerHand: new[] { DeckRules.GetCardById(DiamondOneCardId) },
                currentTrickPlayedCards: CreateSequentialPlays(ThreePlayers),
                candidateCard: DeckRules.GetCardById(DiamondOneCardId));

            TrickPlayValidationResult result = TrickFollowSuitRules.ValidatePlay(context);

            Assert.That(result.RejectionReason, Is.EqualTo(TrickPlayRejectionReason.InvalidPlayContext));
        }

        [Test]
        public void ValidatePlay_CompletedTrickAndWrongTurn_PrioritizesTrickAlreadyCompleted()
        {
            TrickPlayContext context = CreateContext(
                playerSeat: SeatOne,
                currentTurnSeat: SeatTwo,
                playerCount: ThreePlayers,
                playerHand: new[] { DeckRules.GetCardById(DiamondOneCardId) },
                currentTrickPlayedCards: CreateSequentialPlays(ThreePlayers),
                candidateCard: DeckRules.GetCardById(DiamondOneCardId));

            TrickPlayValidationResult result = TrickFollowSuitRules.ValidatePlay(context);

            Assert.That(result.RejectionReason, Is.EqualTo(TrickPlayRejectionReason.TrickAlreadyCompleted));
        }

        [Test]
        public void ValidatePlay_WrongTurnAndCardMissingFromHand_PrioritizesNotPlayerTurn()
        {
            TrickPlayContext context = CreateContext(
                playerSeat: SeatOne,
                currentTurnSeat: SeatTwo,
                playerHand: new[] { DeckRules.GetCardById(DiamondOneCardId) },
                currentTrickPlayedCards: Array.Empty<TrickCardPlay>(),
                candidateCard: DeckRules.GetCardById(ClubOneCardId));

            TrickPlayValidationResult result = TrickFollowSuitRules.ValidatePlay(context);

            Assert.That(result.RejectionReason, Is.EqualTo(TrickPlayRejectionReason.NotPlayerTurn));
        }

        [Test]
        public void ValidatePlay_CardMissingFromHandAndOffSuit_PrioritizesCardNotInHand()
        {
            TrickPlayContext context = CreateContext(
                playerHand: new[] { DeckRules.GetCardById(DiamondTwoCardId) },
                currentTrickPlayedCards: new[] { CreatePlay(SeatZero, DiamondFiveCardId, PlayOrderFirst) },
                candidateCard: DeckRules.GetCardById(ClubOneCardId));

            TrickPlayValidationResult result = TrickFollowSuitRules.ValidatePlay(context);

            Assert.That(result.RejectionReason, Is.EqualTo(TrickPlayRejectionReason.CardNotInHand));
        }

        [Test]
        public void GetPlayableCards_NullPlayerHand_ReturnsEmptyList()
        {
            IReadOnlyList<int> playableCards = TrickFollowSuitRules.GetPlayableCards(
                null,
                Array.Empty<TrickCardPlay>());

            Assert.That(playableCards, Is.Empty);
        }

        [Test]
        public void GetPlayableCards_EmptyPlayerHand_ReturnsEmptyList()
        {
            IReadOnlyList<int> playableCards = TrickFollowSuitRules.GetPlayableCards(
                Array.Empty<Card>(),
                Array.Empty<TrickCardPlay>());

            Assert.That(playableCards, Is.Empty);
        }

        [Test]
        public void GetPlayableCards_NullTrickPlayedCards_ReturnsAllHandCardIds()
        {
            Card[] hand =
            {
                DeckRules.GetCardById(DiamondTwoCardId),
                DeckRules.GetCardById(ClubOneCardId),
                DeckRules.GetCardById(SpecialSpadeCardId)
            };

            IReadOnlyList<int> playableCards = TrickFollowSuitRules.GetPlayableCards(hand, null);

            Assert.That(playableCards, Is.EqualTo(new[] { DiamondTwoCardId, ClubOneCardId, SpecialSpadeCardId }));
        }

        [Test]
        public void GetPlayableCards_EmptyTrickPlayedCards_ReturnsAllHandCardIds()
        {
            Card[] hand =
            {
                DeckRules.GetCardById(DiamondTwoCardId),
                DeckRules.GetCardById(ClubOneCardId),
                DeckRules.GetCardById(SpecialSpadeCardId)
            };

            IReadOnlyList<int> playableCards = TrickFollowSuitRules.GetPlayableCards(
                hand,
                Array.Empty<TrickCardPlay>());

            Assert.That(playableCards, Is.EqualTo(new[] { DiamondTwoCardId, ClubOneCardId, SpecialSpadeCardId }));
        }

        [Test]
        public void GetPlayableCards_HoldingLeadSuit_ReturnsLeadSuitAndSpecialCards()
        {
            Card[] hand =
            {
                DeckRules.GetCardById(DiamondTwoCardId),
                DeckRules.GetCardById(ClubOneCardId),
                DeckRules.GetCardById(DiamondSevenCardId),
                DeckRules.GetCardById(SpecialHeartCardId)
            };
            TrickCardPlay[] trickPlays = { CreatePlay(SeatZero, DiamondFiveCardId, PlayOrderFirst) };

            IReadOnlyList<int> playableCards = TrickFollowSuitRules.GetPlayableCards(hand, trickPlays);

            Assert.That(playableCards, Is.EqualTo(new[] { DiamondTwoCardId, DiamondSevenCardId, SpecialHeartCardId }));
        }

        [Test]
        public void GetPlayableCards_VoidInLeadSuit_ReturnsAllHandCardIds()
        {
            Card[] hand =
            {
                DeckRules.GetCardById(ClubOneCardId),
                DeckRules.GetCardById(HeartOneCardId),
                DeckRules.GetCardById(SpecialSpadeCardId)
            };
            TrickCardPlay[] trickPlays = { CreatePlay(SeatZero, DiamondFiveCardId, PlayOrderFirst) };

            IReadOnlyList<int> playableCards = TrickFollowSuitRules.GetPlayableCards(hand, trickPlays);

            Assert.That(playableCards, Is.EqualTo(new[] { ClubOneCardId, HeartOneCardId, SpecialSpadeCardId }));
        }

        [Test]
        public void GetPlayableCards_SpecialLeadSuitWithSpecialInHand_ReturnsOnlySpecialCards()
        {
            Card[] hand =
            {
                DeckRules.GetCardById(DiamondTwoCardId),
                DeckRules.GetCardById(SpecialHeartCardId),
                DeckRules.GetCardById(SpecialDiamondCardId)
            };
            TrickCardPlay[] trickPlays = { CreatePlay(SeatZero, SpecialSpadeCardId, PlayOrderFirst) };

            IReadOnlyList<int> playableCards = TrickFollowSuitRules.GetPlayableCards(hand, trickPlays);

            Assert.That(playableCards, Is.EqualTo(new[] { SpecialHeartCardId, SpecialDiamondCardId }));
        }

        [Test]
        public void GetPlayableCards_UnorderedTrickPlays_FiltersUsingLowestPlayOrderSuit()
        {
            Card[] hand =
            {
                DeckRules.GetCardById(DiamondTwoCardId),
                DeckRules.GetCardById(ClubThreeCardId),
                DeckRules.GetCardById(SpecialSpadeCardId)
            };
            TrickCardPlay[] trickPlays =
            {
                CreatePlay(SeatOne, ClubOneCardId, PlayOrderSecond),
                CreatePlay(SeatZero, DiamondFiveCardId, PlayOrderFirst)
            };

            IReadOnlyList<int> playableCards = TrickFollowSuitRules.GetPlayableCards(hand, trickPlays);

            Assert.That(playableCards, Is.EqualTo(new[] { DiamondTwoCardId, SpecialSpadeCardId }));
        }

        private static TrickPlayContext CreateContext(
            IReadOnlyList<Card> playerHand,
            IReadOnlyList<TrickCardPlay> currentTrickPlayedCards,
            Card candidateCard,
            byte playerSeat = SeatOne,
            byte currentTurnSeat = SeatOne,
            int playerCount = ThreePlayers)
        {
            return new TrickPlayContext
            {
                PlayerSeat = playerSeat,
                CurrentTurnSeat = currentTurnSeat,
                PlayerCount = playerCount,
                PlayerHand = playerHand,
                CurrentTrickPlayedCards = currentTrickPlayedCards,
                CandidateCard = candidateCard
            };
        }

        private static TrickCardPlay CreatePlay(byte seat, int cardId, byte playOrder)
        {
            return new TrickCardPlay
            {
                Seat = seat,
                Card = DeckRules.GetCardById(cardId),
                PlayOrder = playOrder
            };
        }

        private static TrickCardPlay[] CreateSequentialPlays(int playCount)
        {
            TrickCardPlay[] plays = new TrickCardPlay[playCount];
            for (int index = 0; index < playCount; index++)
            {
                plays[index] = CreatePlay((byte)index, DeckRules.MinimumCardId + index, (byte)index);
            }

            return plays;
        }
    }
}
