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
        private const int ThreePlayers = 3;
        private const int FourPlayers = 4;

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
                candidateCard: DeckRules.GetCardById(1));

            TrickPlayValidationResult result = TrickFollowSuitRules.ValidatePlay(context);

            Assert.That(result.RejectionReason, Is.EqualTo(TrickPlayRejectionReason.InvalidPlayContext));
        }

        [Test]
        public void ValidatePlay_NullTrickPlayedCards_ReturnsInvalidPlayContext()
        {
            Card candidateCard = DeckRules.GetCardById(1);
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
                playerHand: new[] { DeckRules.GetCardById(1) },
                currentTrickPlayedCards: Array.Empty<TrickCardPlay>(),
                candidateCard: null);

            TrickPlayValidationResult result = TrickFollowSuitRules.ValidatePlay(context);

            Assert.That(result.RejectionReason, Is.EqualTo(TrickPlayRejectionReason.InvalidPlayContext));
        }

        [TestCase(0)]
        [TestCase(2)]
        [TestCase(5)]
        public void ValidatePlay_UnsupportedPlayerCount_ReturnsInvalidPlayContext(int playerCount)
        {
            Card candidateCard = DeckRules.GetCardById(1);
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
            Card candidateCard = DeckRules.GetCardById(5);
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
            Card candidateCard = DeckRules.GetCardById(1);
            TrickPlayContext context = CreateContext(
                playerSeat: 1,
                currentTurnSeat: 2,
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
                playerHand: new[] { DeckRules.GetCardById(1), DeckRules.GetCardById(10) },
                currentTrickPlayedCards: Array.Empty<TrickCardPlay>(),
                candidateCard: DeckRules.GetCardById(2));

            TrickPlayValidationResult result = TrickFollowSuitRules.ValidatePlay(context);

            Assert.That(result.RejectionReason, Is.EqualTo(TrickPlayRejectionReason.CardNotInHand));
        }

        [TestCase(1)]
        [TestCase(37)]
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
            Card candidateCard = DeckRules.GetCardById(1);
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
            Card candidateCard = DeckRules.GetCardById(2);
            TrickPlayContext context = CreateContext(
                playerHand: new[] { candidateCard, DeckRules.GetCardById(10) },
                currentTrickPlayedCards: new[] { CreatePlay(0, 5, 0) },
                candidateCard: candidateCard);

            TrickPlayValidationResult result = TrickFollowSuitRules.ValidatePlay(context);

            Assert.That(result.IsLegal, Is.True);
        }

        [Test]
        public void ValidatePlay_HoldingLeadSuitAndPlayingDifferentNormalSuit_IsNotLegal()
        {
            Card offSuitCard = DeckRules.GetCardById(10);
            TrickPlayContext context = CreateContext(
                playerHand: new[] { DeckRules.GetCardById(2), offSuitCard },
                currentTrickPlayedCards: new[] { CreatePlay(0, 5, 0) },
                candidateCard: offSuitCard);

            TrickPlayValidationResult result = TrickFollowSuitRules.ValidatePlay(context);

            Assert.That(result.IsLegal, Is.False);
        }

        [Test]
        public void ValidatePlay_HoldingLeadSuitAndPlayingDifferentNormalSuit_ReturnsMustFollowLeadSuit()
        {
            Card offSuitCard = DeckRules.GetCardById(10);
            TrickPlayContext context = CreateContext(
                playerHand: new[] { DeckRules.GetCardById(2), offSuitCard },
                currentTrickPlayedCards: new[] { CreatePlay(0, 5, 0) },
                candidateCard: offSuitCard);

            TrickPlayValidationResult result = TrickFollowSuitRules.ValidatePlay(context);

            Assert.That(result.RejectionReason, Is.EqualTo(TrickPlayRejectionReason.MustFollowLeadSuit));
        }

        [Test]
        public void ValidatePlay_HoldingLeadSuitAndPlayingSpecialCard_IsLegal()
        {
            Card specialCard = DeckRules.GetCardById(37);
            TrickPlayContext context = CreateContext(
                playerHand: new[] { DeckRules.GetCardById(2), specialCard },
                currentTrickPlayedCards: new[] { CreatePlay(0, 5, 0) },
                candidateCard: specialCard);

            TrickPlayValidationResult result = TrickFollowSuitRules.ValidatePlay(context);

            Assert.That(result.IsLegal, Is.True);
        }

        [Test]
        public void ValidatePlay_VoidInLeadSuitAndPlayingDifferentNormalSuit_IsLegal()
        {
            Card discardCard = DeckRules.GetCardById(10);
            TrickPlayContext context = CreateContext(
                playerHand: new[] { discardCard, DeckRules.GetCardById(19) },
                currentTrickPlayedCards: new[] { CreatePlay(0, 5, 0) },
                candidateCard: discardCard);

            TrickPlayValidationResult result = TrickFollowSuitRules.ValidatePlay(context);

            Assert.That(result.IsLegal, Is.True);
        }

        [Test]
        public void ValidatePlay_SpecialLeadSuitWhileHoldingSpecialAndPlayingNormalCard_ReturnsMustFollowLeadSuit()
        {
            Card normalCard = DeckRules.GetCardById(1);
            TrickPlayContext context = CreateContext(
                playerHand: new[] { normalCard, DeckRules.GetCardById(38) },
                currentTrickPlayedCards: new[] { CreatePlay(0, 37, 0) },
                candidateCard: normalCard);

            TrickPlayValidationResult result = TrickFollowSuitRules.ValidatePlay(context);

            Assert.That(result.RejectionReason, Is.EqualTo(TrickPlayRejectionReason.MustFollowLeadSuit));
        }

        [Test]
        public void ValidatePlay_SpecialLeadSuitWithoutSpecialInHand_AllowsNormalCard()
        {
            Card normalCard = DeckRules.GetCardById(1);
            TrickPlayContext context = CreateContext(
                playerHand: new[] { normalCard, DeckRules.GetCardById(10) },
                currentTrickPlayedCards: new[] { CreatePlay(0, 37, 0) },
                candidateCard: normalCard);

            TrickPlayValidationResult result = TrickFollowSuitRules.ValidatePlay(context);

            Assert.That(result.IsLegal, Is.True);
        }

        [Test]
        public void ValidatePlay_UnorderedTrickPlays_FollowsSuitOfLowestPlayOrder()
        {
            Card clubCard = DeckRules.GetCardById(12);
            TrickPlayContext context = CreateContext(
                playerCount: FourPlayers,
                playerHand: new[] { DeckRules.GetCardById(2), clubCard },
                currentTrickPlayedCards: new[]
                {
                    CreatePlay(1, 10, 1),
                    CreatePlay(0, 5, 0)
                },
                candidateCard: clubCard);

            TrickPlayValidationResult result = TrickFollowSuitRules.ValidatePlay(context);

            Assert.That(result.RejectionReason, Is.EqualTo(TrickPlayRejectionReason.MustFollowLeadSuit));
        }

        [Test]
        public void ValidatePlay_InvalidContextAndCompletedTrick_PrioritizesInvalidPlayContext()
        {
            TrickPlayContext context = CreateContext(
                playerCount: 2,
                playerHand: new[] { DeckRules.GetCardById(1) },
                currentTrickPlayedCards: CreateSequentialPlays(ThreePlayers),
                candidateCard: DeckRules.GetCardById(1));

            TrickPlayValidationResult result = TrickFollowSuitRules.ValidatePlay(context);

            Assert.That(result.RejectionReason, Is.EqualTo(TrickPlayRejectionReason.InvalidPlayContext));
        }

        [Test]
        public void ValidatePlay_CompletedTrickAndWrongTurn_PrioritizesTrickAlreadyCompleted()
        {
            TrickPlayContext context = CreateContext(
                playerSeat: 1,
                currentTurnSeat: 2,
                playerCount: ThreePlayers,
                playerHand: new[] { DeckRules.GetCardById(1) },
                currentTrickPlayedCards: CreateSequentialPlays(ThreePlayers),
                candidateCard: DeckRules.GetCardById(1));

            TrickPlayValidationResult result = TrickFollowSuitRules.ValidatePlay(context);

            Assert.That(result.RejectionReason, Is.EqualTo(TrickPlayRejectionReason.TrickAlreadyCompleted));
        }

        [Test]
        public void ValidatePlay_WrongTurnAndCardMissingFromHand_PrioritizesNotPlayerTurn()
        {
            TrickPlayContext context = CreateContext(
                playerSeat: 1,
                currentTurnSeat: 2,
                playerHand: new[] { DeckRules.GetCardById(1) },
                currentTrickPlayedCards: Array.Empty<TrickCardPlay>(),
                candidateCard: DeckRules.GetCardById(10));

            TrickPlayValidationResult result = TrickFollowSuitRules.ValidatePlay(context);

            Assert.That(result.RejectionReason, Is.EqualTo(TrickPlayRejectionReason.NotPlayerTurn));
        }

        [Test]
        public void ValidatePlay_CardMissingFromHandAndOffSuit_PrioritizesCardNotInHand()
        {
            TrickPlayContext context = CreateContext(
                playerHand: new[] { DeckRules.GetCardById(2) },
                currentTrickPlayedCards: new[] { CreatePlay(0, 5, 0) },
                candidateCard: DeckRules.GetCardById(10));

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
            Card[] hand = { DeckRules.GetCardById(2), DeckRules.GetCardById(10), DeckRules.GetCardById(37) };

            IReadOnlyList<int> playableCards = TrickFollowSuitRules.GetPlayableCards(hand, null);

            Assert.That(playableCards, Is.EqualTo(new[] { 2, 10, 37 }));
        }

        [Test]
        public void GetPlayableCards_EmptyTrickPlayedCards_ReturnsAllHandCardIds()
        {
            Card[] hand = { DeckRules.GetCardById(2), DeckRules.GetCardById(10), DeckRules.GetCardById(37) };

            IReadOnlyList<int> playableCards = TrickFollowSuitRules.GetPlayableCards(
                hand,
                Array.Empty<TrickCardPlay>());

            Assert.That(playableCards, Is.EqualTo(new[] { 2, 10, 37 }));
        }

        [Test]
        public void GetPlayableCards_HoldingLeadSuit_ReturnsLeadSuitAndSpecialCards()
        {
            Card[] hand =
            {
                DeckRules.GetCardById(2),
                DeckRules.GetCardById(10),
                DeckRules.GetCardById(7),
                DeckRules.GetCardById(38)
            };
            TrickCardPlay[] trickPlays = { CreatePlay(0, 5, 0) };

            IReadOnlyList<int> playableCards = TrickFollowSuitRules.GetPlayableCards(hand, trickPlays);

            Assert.That(playableCards, Is.EqualTo(new[] { 2, 7, 38 }));
        }

        [Test]
        public void GetPlayableCards_VoidInLeadSuit_ReturnsAllHandCardIds()
        {
            Card[] hand = { DeckRules.GetCardById(10), DeckRules.GetCardById(19), DeckRules.GetCardById(37) };
            TrickCardPlay[] trickPlays = { CreatePlay(0, 5, 0) };

            IReadOnlyList<int> playableCards = TrickFollowSuitRules.GetPlayableCards(hand, trickPlays);

            Assert.That(playableCards, Is.EqualTo(new[] { 10, 19, 37 }));
        }

        [Test]
        public void GetPlayableCards_SpecialLeadSuitWithSpecialInHand_ReturnsOnlySpecialCards()
        {
            Card[] hand = { DeckRules.GetCardById(2), DeckRules.GetCardById(38), DeckRules.GetCardById(40) };
            TrickCardPlay[] trickPlays = { CreatePlay(0, 37, 0) };

            IReadOnlyList<int> playableCards = TrickFollowSuitRules.GetPlayableCards(hand, trickPlays);

            Assert.That(playableCards, Is.EqualTo(new[] { 38, 40 }));
        }

        [Test]
        public void GetPlayableCards_UnorderedTrickPlays_FiltersUsingLowestPlayOrderSuit()
        {
            Card[] hand = { DeckRules.GetCardById(2), DeckRules.GetCardById(12), DeckRules.GetCardById(37) };
            TrickCardPlay[] trickPlays =
            {
                CreatePlay(1, 10, 1),
                CreatePlay(0, 5, 0)
            };

            IReadOnlyList<int> playableCards = TrickFollowSuitRules.GetPlayableCards(hand, trickPlays);

            Assert.That(playableCards, Is.EqualTo(new[] { 2, 37 }));
        }

        private static TrickPlayContext CreateContext(
            IReadOnlyList<Card> playerHand,
            IReadOnlyList<TrickCardPlay> currentTrickPlayedCards,
            Card candidateCard,
            byte playerSeat = 1,
            byte currentTurnSeat = 1,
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
                plays[index] = CreatePlay((byte)index, index + 1, (byte)index);
            }

            return plays;
        }
    }
}
