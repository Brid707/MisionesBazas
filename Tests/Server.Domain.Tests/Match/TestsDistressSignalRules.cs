using System;
using System.Collections.Generic;
using System.Linq;
using Domain;
using NUnit.Framework;
using TrickTakingMissions.Rules.Models;
using TrickTakingMissions.Rules.Rules;

namespace Server.Domain.Tests.Match
{
    [TestFixture]
    public sealed class TestsDistressSignalRules
    {
        private const int FirstTrickNumber = 1;
        private const int SecondTrickNumber = 2;
        private const int TwoPlayers = 2;
        private const int FivePlayers = 5;
        private const int CardsPerTestHand = 2;

        private const byte SeatZero = 0;
        private const byte SeatOne = 1;
        private const byte SeatTwo = 2;
        private const byte SeatThree = 3;
        private const byte SeatFour = 4;

        private const int SeatZeroPassCardId = 1;
        private const int SeatZeroKeepCardId = 2;
        private const int SeatOnePassCardId = 10;
        private const int SeatOneKeepCardId = 11;
        private const int SeatTwoPassCardId = 19;
        private const int SeatTwoKeepCardId = 20;
        private const int SeatThreePassCardId = 28;
        private const int SeatThreeKeepCardId = 29;
        private const int SeatFourPassCardId = 30;
        private const int SeatFourKeepCardId = 31;
        private const int UnownedCardId = 36;
        private const int SpecialSpadeCardId = 37;

        [TestCase(PassDirection.Left)]
        [TestCase(PassDirection.Right)]
        public void CanExecuteDistressSignal_ValidThreePlayerContext_ReturnsTrue(PassDirection direction)
        {
            DistressSignalContext context = CreateThreePlayerContext(agreedDirection: direction);

            bool canExecute = DistressSignalRules.CanExecuteDistressSignal(context);

            Assert.That(canExecute, Is.True);
        }

        [TestCase(PassDirection.Left)]
        [TestCase(PassDirection.Right)]
        public void CanExecuteDistressSignal_ValidFourPlayerContext_ReturnsTrue(PassDirection direction)
        {
            DistressSignalContext context = CreateFourPlayerContext(agreedDirection: direction);

            bool canExecute = DistressSignalRules.CanExecuteDistressSignal(context);

            Assert.That(canExecute, Is.True);
        }

        [Test]
        public void CanExecuteDistressSignal_NullContext_ReturnsFalse()
        {
            DistressSignalContext context = null;

            bool canExecute = DistressSignalRules.CanExecuteDistressSignal(context);

            Assert.That(canExecute, Is.False);
        }

        [Test]
        public void CanExecuteDistressSignal_NullHandsBySeat_ReturnsFalse()
        {
            DistressSignalContext context = CreateThreePlayerContext() with { HandsBySeat = null };

            bool canExecute = DistressSignalRules.CanExecuteDistressSignal(context);

            Assert.That(canExecute, Is.False);
        }

        [Test]
        public void CanExecuteDistressSignal_NullSelectedCards_ReturnsFalse()
        {
            DistressSignalContext context = CreateThreePlayerContext() with { SelectedPassCardsBySeat = null };

            bool canExecute = DistressSignalRules.CanExecuteDistressSignal(context);

            Assert.That(canExecute, Is.False);
        }

        [Test]
        public void CanExecuteDistressSignal_AfterFirstTrick_ReturnsFalse()
        {
            DistressSignalContext context = CreateThreePlayerContext(currentTrickNumber: SecondTrickNumber);

            bool canExecute = DistressSignalRules.CanExecuteDistressSignal(context);

            Assert.That(canExecute, Is.False);
        }

        [Test]
        public void CanExecuteDistressSignal_TrickInProgress_ReturnsFalse()
        {
            DistressSignalContext context = CreateThreePlayerContext(isTrickInProgress: true);

            bool canExecute = DistressSignalRules.CanExecuteDistressSignal(context);

            Assert.That(canExecute, Is.False);
        }

        [Test]
        public void CanExecuteDistressSignal_AlreadyUsedDistressSignal_ReturnsFalse()
        {
            DistressSignalContext context = CreateThreePlayerContext(hasUsedDistressSignal: true);

            bool canExecute = DistressSignalRules.CanExecuteDistressSignal(context);

            Assert.That(canExecute, Is.False);
        }

        [Test]
        public void CanExecuteDistressSignal_PlayerAlreadyCommunicated_ReturnsFalse()
        {
            DistressSignalContext context = CreateThreePlayerContext(hasAnyPlayerCommunicated: true);

            bool canExecute = DistressSignalRules.CanExecuteDistressSignal(context);

            Assert.That(canExecute, Is.False);
        }

        [Test]
        public void CanExecuteDistressSignal_NoneDirection_ReturnsFalse()
        {
            DistressSignalContext context = CreateThreePlayerContext(agreedDirection: PassDirection.None);

            bool canExecute = DistressSignalRules.CanExecuteDistressSignal(context);

            Assert.That(canExecute, Is.False);
        }

        [TestCase(TwoPlayers)]
        [TestCase(FivePlayers)]
        public void CanExecuteDistressSignal_UnsupportedPlayerCount_ReturnsFalse(int playerCount)
        {
            DistressSignalContext context = CreateContextForCount(playerCount);

            bool canExecute = DistressSignalRules.CanExecuteDistressSignal(context);

            Assert.That(canExecute, Is.False);
        }

        [Test]
        public void CanExecuteDistressSignal_MissingSeatSelection_ReturnsFalse()
        {
            Dictionary<byte, Card> incompleteSelections = new Dictionary<byte, Card>
            {
                [SeatZero] = DeckRuleSet.GetCardById(SeatZeroPassCardId),
                [SeatOne] = DeckRuleSet.GetCardById(SeatOnePassCardId)
            };
            DistressSignalContext context = CreateThreePlayerContext() with
            {
                SelectedPassCardsBySeat = incompleteSelections
            };

            bool canExecute = DistressSignalRules.CanExecuteDistressSignal(context);

            Assert.That(canExecute, Is.False);
        }

        [Test]
        public void CanExecuteDistressSignal_NullHandForSeat_ReturnsFalse()
        {
            IReadOnlyList<Card>[] hands =
            {
                null,
                CreateHand(SeatOnePassCardId, SeatOneKeepCardId),
                CreateHand(SeatTwoPassCardId, SeatTwoKeepCardId)
            };
            DistressSignalContext context = CreateThreePlayerContext() with { HandsBySeat = hands };

            bool canExecute = DistressSignalRules.CanExecuteDistressSignal(context);

            Assert.That(canExecute, Is.False);
        }

        [Test]
        public void CanExecuteDistressSignal_NullSelectedCardForSeat_ReturnsFalse()
        {
            Dictionary<byte, Card> selections = CreateThreePlayerSelections();
            selections[SeatOne] = null;
            DistressSignalContext context = CreateThreePlayerContext() with { SelectedPassCardsBySeat = selections };

            bool canExecute = DistressSignalRules.CanExecuteDistressSignal(context);

            Assert.That(canExecute, Is.False);
        }

        [Test]
        public void CanExecuteDistressSignal_SpecialCardSelected_ReturnsFalse()
        {
            IReadOnlyList<Card>[] hands =
            {
                CreateHand(SpecialSpadeCardId, SeatZeroKeepCardId),
                CreateHand(SeatOnePassCardId, SeatOneKeepCardId),
                CreateHand(SeatTwoPassCardId, SeatTwoKeepCardId)
            };
            Dictionary<byte, Card> selections = CreateThreePlayerSelections();
            selections[SeatZero] = DeckRuleSet.GetCardById(SpecialSpadeCardId);
            DistressSignalContext context = CreateThreePlayerContext() with
            {
                HandsBySeat = hands,
                SelectedPassCardsBySeat = selections
            };

            bool canExecute = DistressSignalRules.CanExecuteDistressSignal(context);

            Assert.That(canExecute, Is.False);
        }

        [Test]
        public void CanExecuteDistressSignal_SelectedCardNotInHand_ReturnsFalse()
        {
            Dictionary<byte, Card> selections = CreateThreePlayerSelections();
            selections[SeatTwo] = DeckRuleSet.GetCardById(UnownedCardId);
            DistressSignalContext context = CreateThreePlayerContext() with { SelectedPassCardsBySeat = selections };

            bool canExecute = DistressSignalRules.CanExecuteDistressSignal(context);

            Assert.That(canExecute, Is.False);
        }

        [Test]
        public void ExecuteCardPass_PassLeftThreePlayers_DeliversSeatZeroCardToSeatOne()
        {
            DistressSignalContext context = CreateThreePlayerContext(agreedDirection: PassDirection.Left);

            IReadOnlyList<IReadOnlyList<Card>> updatedHands = DistressSignalRules.ExecuteCardPass(context);

            Assert.That(updatedHands[SeatOne].Select(card => card.IdCard), Does.Contain(SeatZeroPassCardId));
        }

        [Test]
        public void ExecuteCardPass_PassLeftThreePlayers_WrapsLastSeatCardToSeatZero()
        {
            DistressSignalContext context = CreateThreePlayerContext(agreedDirection: PassDirection.Left);

            IReadOnlyList<IReadOnlyList<Card>> updatedHands = DistressSignalRules.ExecuteCardPass(context);

            Assert.That(updatedHands[SeatZero].Select(card => card.IdCard), Does.Contain(SeatTwoPassCardId));
        }

        [Test]
        public void ExecuteCardPass_PassLeftThreePlayers_RemovesPassedCardFromSenderHand()
        {
            DistressSignalContext context = CreateThreePlayerContext(agreedDirection: PassDirection.Left);

            IReadOnlyList<IReadOnlyList<Card>> updatedHands = DistressSignalRules.ExecuteCardPass(context);

            Assert.That(updatedHands[SeatZero].Select(card => card.IdCard), Does.Not.Contain(SeatZeroPassCardId));
        }

        [Test]
        public void ExecuteCardPass_PassLeftThreePlayers_PreservesHandSizes()
        {
            DistressSignalContext context = CreateThreePlayerContext(agreedDirection: PassDirection.Left);

            IReadOnlyList<IReadOnlyList<Card>> updatedHands = DistressSignalRules.ExecuteCardPass(context);

            Assert.That(updatedHands.Select(hand => hand.Count), Is.All.EqualTo(CardsPerTestHand));
        }

        [Test]
        public void ExecuteCardPass_PassLeftThreePlayers_DoesNotMutateOriginalHands()
        {
            DistressSignalContext context = CreateThreePlayerContext(agreedDirection: PassDirection.Left);

            DistressSignalRules.ExecuteCardPass(context);

            Assert.That(context.HandsBySeat[SeatZero].Select(card => card.IdCard), Does.Contain(SeatZeroPassCardId));
        }

        [Test]
        public void ExecuteCardPass_PassRightFourPlayers_WrapsSeatZeroCardToSeatThree()
        {
            DistressSignalContext context = CreateFourPlayerContext(agreedDirection: PassDirection.Right);

            IReadOnlyList<IReadOnlyList<Card>> updatedHands = DistressSignalRules.ExecuteCardPass(context);

            Assert.That(updatedHands[SeatThree].Select(card => card.IdCard), Does.Contain(SeatZeroPassCardId));
        }

        [Test]
        public void ExecuteCardPass_PassRightFourPlayers_DeliversSeatOneCardToSeatZero()
        {
            DistressSignalContext context = CreateFourPlayerContext(agreedDirection: PassDirection.Right);

            IReadOnlyList<IReadOnlyList<Card>> updatedHands = DistressSignalRules.ExecuteCardPass(context);

            Assert.That(updatedHands[SeatZero].Select(card => card.IdCard), Does.Contain(SeatOnePassCardId));
        }

        [Test]
        public void ExecuteCardPass_InvalidDirection_ThrowsArgumentOutOfRangeException()
        {
            DistressSignalContext context = CreateThreePlayerContext(agreedDirection: PassDirection.None);

            TestDelegate executePass = () => DistressSignalRules.ExecuteCardPass(context);

            Assert.That(executePass, Throws.TypeOf<ArgumentOutOfRangeException>());
        }

        private static IReadOnlyList<Card> CreateHand(int firstCardId, int secondCardId)
        {
            return new[]
            {
                DeckRuleSet.GetCardById(firstCardId),
                DeckRuleSet.GetCardById(secondCardId)
            };
        }

        private static Dictionary<byte, Card> CreateThreePlayerSelections()
        {
            return new Dictionary<byte, Card>
            {
                [SeatZero] = DeckRuleSet.GetCardById(SeatZeroPassCardId),
                [SeatOne] = DeckRuleSet.GetCardById(SeatOnePassCardId),
                [SeatTwo] = DeckRuleSet.GetCardById(SeatTwoPassCardId)
            };
        }

        private static DistressSignalContext CreateThreePlayerContext(int currentTrickNumber = FirstTrickNumber,
            bool isTrickInProgress = false, bool hasUsedDistressSignal = false, bool hasAnyPlayerCommunicated = false,
            PassDirection agreedDirection = PassDirection.Left)
        {
            return new DistressSignalContext
            {
                CurrentTrickNumber = currentTrickNumber,
                IsTrickInProgress = isTrickInProgress,
                HasUsedDistressSignal = hasUsedDistressSignal,
                HasAnyPlayerCommunicated = hasAnyPlayerCommunicated,
                AgreedDirection = agreedDirection,
                HandsBySeat = new[]
                {
                    CreateHand(SeatZeroPassCardId, SeatZeroKeepCardId),
                    CreateHand(SeatOnePassCardId, SeatOneKeepCardId),
                    CreateHand(SeatTwoPassCardId, SeatTwoKeepCardId)
                },
                SelectedPassCardsBySeat = CreateThreePlayerSelections()
            };
        }

        private static DistressSignalContext CreateFourPlayerContext(PassDirection agreedDirection)
        {
            return new DistressSignalContext
            {
                CurrentTrickNumber = FirstTrickNumber,
                IsTrickInProgress = false,
                HasUsedDistressSignal = false,
                HasAnyPlayerCommunicated = false,
                AgreedDirection = agreedDirection,
                HandsBySeat = new[]
                {
                    CreateHand(SeatZeroPassCardId, SeatZeroKeepCardId),
                    CreateHand(SeatOnePassCardId, SeatOneKeepCardId),
                    CreateHand(SeatTwoPassCardId, SeatTwoKeepCardId),
                    CreateHand(SeatThreePassCardId, SeatThreeKeepCardId)
                },
                SelectedPassCardsBySeat = new Dictionary<byte, Card>
                {
                    [SeatZero] = DeckRuleSet.GetCardById(SeatZeroPassCardId),
                    [SeatOne] = DeckRuleSet.GetCardById(SeatOnePassCardId),
                    [SeatTwo] = DeckRuleSet.GetCardById(SeatTwoPassCardId),
                    [SeatThree] = DeckRuleSet.GetCardById(SeatThreePassCardId)
                }
            };
        }

        private static DistressSignalContext CreateContextForCount(int playerCount)
        {
            List<IReadOnlyList<Card>> hands = new List<IReadOnlyList<Card>>
            {
                CreateHand(SeatZeroPassCardId, SeatZeroKeepCardId),
                CreateHand(SeatOnePassCardId, SeatOneKeepCardId)
            };
            Dictionary<byte, Card> selections = new Dictionary<byte, Card>
            {
                [SeatZero] = DeckRuleSet.GetCardById(SeatZeroPassCardId),
                [SeatOne] = DeckRuleSet.GetCardById(SeatOnePassCardId)
            };
            if (playerCount == FivePlayers)
            {
                hands.Add(CreateHand(SeatTwoPassCardId, SeatTwoKeepCardId));
                hands.Add(CreateHand(SeatThreePassCardId, SeatThreeKeepCardId));
                hands.Add(CreateHand(SeatFourPassCardId, SeatFourKeepCardId));
                selections[SeatTwo] = DeckRuleSet.GetCardById(SeatTwoPassCardId);
                selections[SeatThree] = DeckRuleSet.GetCardById(SeatThreePassCardId);
                selections[SeatFour] = DeckRuleSet.GetCardById(SeatFourPassCardId);
            }

            return new DistressSignalContext
            {
                CurrentTrickNumber = FirstTrickNumber,
                AgreedDirection = PassDirection.Left,
                HandsBySeat = hands,
                SelectedPassCardsBySeat = selections
            };
        }
    }
}
