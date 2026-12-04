using System.Collections.Generic;
using NUnit.Framework;
using TrickTakingMissions.Rules.Enums;
using TrickTakingMissions.Rules.Models;
using TrickTakingMissions.Rules.Rules;

namespace Shared.Rules.Tests.Rules
{
    [TestFixture]
    public sealed class TestsRadioCommunicationRules
    {
        private const int TrickZero = 0;
        private const int TrickOne = 1;
        private const int TrickTwo = 2;
        private const int TrickThree = 3;
        private const int TrickFour = 4;
        private const int DiamondTwoCardId = 2;
        private const int DiamondFourCardId = 4;
        private const int DiamondFiveCardId = 5;
        private const int DiamondEightCardId = 8;
        private const int ClubOneCardId = 10;
        private const int ClubThreeCardId = 12;
        private const int HeartOneCardId = 19;
        private const int SpecialSpadeCardId = 37;

        [TestCase(CommunicationRuleType.Standard, TrickOne)]
        [TestCase(CommunicationRuleType.Interference, TrickOne)]
        [TestCase(CommunicationRuleType.DisruptionUntilTrick2, TrickTwo)]
        [TestCase(CommunicationRuleType.DisruptionUntilTrick2, TrickThree)]
        [TestCase(CommunicationRuleType.DisruptionUntilTrick3, TrickThree)]
        [TestCase(CommunicationRuleType.DisruptionUntilTrick3, TrickFour)]
        public void GetAvailabilityRejection_AllowedTrickAndState_ReturnsNone(CommunicationRuleType communicationRule,
            int currentTrickNumber)
        {
            RadioCommunicationContext context = new RadioContextBuilder
            {
                CommunicationRule = communicationRule,
                CurrentTrickNumber = currentTrickNumber
            }.Build();

            RadioCommunicationRejectionReason reason = RadioCommunicationRules.GetAvailabilityRejection(context);

            Assert.That(reason, Is.EqualTo(RadioCommunicationRejectionReason.None));
        }

        [TestCase(CommunicationRuleType.DisruptionUntilTrick2, TrickZero)]
        [TestCase(CommunicationRuleType.DisruptionUntilTrick2, TrickOne)]
        [TestCase(CommunicationRuleType.DisruptionUntilTrick3, TrickOne)]
        [TestCase(CommunicationRuleType.DisruptionUntilTrick3, TrickTwo)]
        public void GetAvailabilityRejection_DisruptedTrick_ReturnsDisruptedUntilTrick(
            CommunicationRuleType communicationRule, int currentTrickNumber)
        {
            RadioCommunicationContext context = new RadioContextBuilder
            {
                CommunicationRule = communicationRule,
                CurrentTrickNumber = currentTrickNumber
            }.Build();

            RadioCommunicationRejectionReason reason = RadioCommunicationRules.GetAvailabilityRejection(context);

            Assert.That(reason, Is.EqualTo(RadioCommunicationRejectionReason.DisruptedUntilTrick));
        }

        [Test]
        public void GetAvailabilityRejection_TrickInProgress_ReturnsCannotCommunicateDuringActiveTrick()
        {
            RadioCommunicationContext context = new RadioContextBuilder
            {
                IsTrickInProgress = true
            }.Build();

            RadioCommunicationRejectionReason reason = RadioCommunicationRules.GetAvailabilityRejection(context);

            Assert.That(reason, Is.EqualTo(RadioCommunicationRejectionReason.CannotCommunicateDuringActiveTrick));
        }

        [Test]
        public void GetAvailabilityRejection_SilencedByCaptain_ReturnsSilencedByCaptain()
        {
            RadioCommunicationContext context = new RadioContextBuilder
            {
                IsSilencedByCaptain = true
            }.Build();

            RadioCommunicationRejectionReason reason = RadioCommunicationRules.GetAvailabilityRejection(context);

            Assert.That(reason, Is.EqualTo(RadioCommunicationRejectionReason.SilencedByCaptain));
        }

        [Test]
        public void GetAvailabilityRejection_AlreadyCommunicated_ReturnsAlreadyCommunicatedThisAttempt()
        {
            RadioCommunicationContext context = new RadioContextBuilder
            {
                HasCommunicatedThisAttempt = true
            }.Build();

            RadioCommunicationRejectionReason reason = RadioCommunicationRules.GetAvailabilityRejection(context);

            Assert.That(reason, Is.EqualTo(RadioCommunicationRejectionReason.AlreadyCommunicatedThisAttempt));
        }

        [Test]
        public void GetAvailabilityRejection_DisruptedAndTrickInProgress_PrioritizesActiveTrick()
        {
            RadioCommunicationContext context = new RadioContextBuilder
            {
                CommunicationRule = CommunicationRuleType.DisruptionUntilTrick3,
                CurrentTrickNumber = TrickOne,
                IsTrickInProgress = true
            }.Build();

            RadioCommunicationRejectionReason reason = RadioCommunicationRules.GetAvailabilityRejection(context);

            Assert.That(reason, Is.EqualTo(RadioCommunicationRejectionReason.CannotCommunicateDuringActiveTrick));
        }

        [Test]
        public void GetAvailabilityRejection_TrickInProgressAndSilenced_PrioritizesSilencedByCaptain()
        {
            RadioCommunicationContext context = new RadioContextBuilder
            {
                IsTrickInProgress = true,
                IsSilencedByCaptain = true
            }.Build();

            RadioCommunicationRejectionReason reason = RadioCommunicationRules.GetAvailabilityRejection(context);

            Assert.That(reason, Is.EqualTo(RadioCommunicationRejectionReason.SilencedByCaptain));
        }

        [Test]
        public void GetAvailabilityRejection_AllAvailabilityFlagsSet_PrioritizesAlreadyCommunicated()
        {
            RadioCommunicationContext context = new RadioContextBuilder
            {
                CommunicationRule = CommunicationRuleType.DisruptionUntilTrick3,
                CurrentTrickNumber = TrickOne,
                IsTrickInProgress = true,
                IsSilencedByCaptain = true,
                HasCommunicatedThisAttempt = true
            }.Build();

            RadioCommunicationRejectionReason reason = RadioCommunicationRules.GetAvailabilityRejection(context);

            Assert.That(reason, Is.EqualTo(RadioCommunicationRejectionReason.AlreadyCommunicatedThisAttempt));
        }

        [Test]
        public void ValidateCommunication_AvailabilityBlocked_IsNotValid()
        {
            RadioCommunicationContext context = new RadioContextBuilder
            {
                IsTrickInProgress = true
            }.Build();

            RadioCommunicationValidationResult result = RadioCommunicationRules.ValidateCommunication(context);

            Assert.That(result.IsValid, Is.False);
        }

        [Test]
        public void ValidateCommunication_AvailabilityBlocked_ReturnsNoneResolvedPosition()
        {
            RadioCommunicationContext context = new RadioContextBuilder
            {
                IsTrickInProgress = true
            }.Build();

            RadioCommunicationValidationResult result = RadioCommunicationRules.ValidateCommunication(context);

            Assert.That(result.ResolvedPosition, Is.EqualTo(RadioTokenPosition.None));
        }

        [Test]
        public void ValidateCommunication_AvailabilityBlocked_PropagatesAvailabilityReason()
        {
            RadioCommunicationContext context = new RadioContextBuilder
            {
                IsSilencedByCaptain = true
            }.Build();

            RadioCommunicationValidationResult result = RadioCommunicationRules.ValidateCommunication(context);

            Assert.That(result.RejectionReason, Is.EqualTo(RadioCommunicationRejectionReason.SilencedByCaptain));
        }

        [Test]
        public void ValidateCommunication_NullCardToCommunicate_ReturnsCardNotInHand()
        {
            RadioCommunicationContext context = new RadioCommunicationContext
            {
                CurrentTrickNumber = TrickOne, CommunicationRule = CommunicationRuleType.Standard,
                HandCards = new[] { DeckRules.GetCardById(DiamondFiveCardId) },
                CardToCommunicate = null, SelectedPosition = RadioTokenPosition.Only
            };

            RadioCommunicationValidationResult result = RadioCommunicationRules.ValidateCommunication(context);

            Assert.That(result.RejectionReason, Is.EqualTo(RadioCommunicationRejectionReason.CardNotInHand));
        }

        [Test]
        public void ValidateCommunication_NullHandCards_ReturnsCardNotInHand()
        {
            RadioCommunicationContext context = new RadioCommunicationContext
            {
                CurrentTrickNumber = TrickOne, CommunicationRule = CommunicationRuleType.Standard, HandCards = null,
                CardToCommunicate = DeckRules.GetCardById(DiamondFiveCardId), SelectedPosition = RadioTokenPosition.Only
            };

            RadioCommunicationValidationResult result = RadioCommunicationRules.ValidateCommunication(context);

            Assert.That(result.RejectionReason, Is.EqualTo(RadioCommunicationRejectionReason.CardNotInHand));
        }

        [Test]
        public void ValidateCommunication_CardMissingFromHand_ReturnsCardNotInHand()
        {
            RadioCommunicationContext context = new RadioContextBuilder
            {
                HandCards = new[]
                {
                    DeckRules.GetCardById(DiamondTwoCardId), DeckRules.GetCardById(ClubOneCardId)
                },
                CardToCommunicate = DeckRules.GetCardById(DiamondFiveCardId)
            }.Build();

            RadioCommunicationValidationResult result = RadioCommunicationRules.ValidateCommunication(context);

            Assert.That(result.RejectionReason, Is.EqualTo(RadioCommunicationRejectionReason.CardNotInHand));
        }

        [Test]
        public void ValidateCommunication_SpecialCardInHand_ReturnsSpecialCardNotAllowed()
        {
            Card specialCard = DeckRules.GetCardById(SpecialSpadeCardId);
            RadioCommunicationContext context = new RadioContextBuilder
            {
                HandCards = new[] { DeckRules.GetCardById(DiamondTwoCardId), specialCard },
                CardToCommunicate = specialCard,
                SelectedPosition = RadioTokenPosition.Only
            }.Build();

            RadioCommunicationValidationResult result = RadioCommunicationRules.ValidateCommunication(context);

            Assert.That(result.RejectionReason, Is.EqualTo(RadioCommunicationRejectionReason.SpecialCardNotAllowed));
        }

        [Test]
        public void ValidateCommunication_SingleCardOfSuitWithOnlyPosition_IsValid()
        {
            Card onlyDiamond = DeckRules.GetCardById(DiamondFourCardId);
            RadioCommunicationContext context = new RadioContextBuilder
            {
                HandCards = new[] { onlyDiamond, DeckRules.GetCardById(ClubThreeCardId) },
                CardToCommunicate = onlyDiamond,
                SelectedPosition = RadioTokenPosition.Only
            }.Build();

            RadioCommunicationValidationResult result = RadioCommunicationRules.ValidateCommunication(context);

            Assert.That(result.IsValid, Is.True);
        }

        [Test]
        public void ValidateCommunication_SingleCardOfSuitWithOnlyPosition_ResolvesOnlyPosition()
        {
            Card onlyDiamond = DeckRules.GetCardById(DiamondFourCardId);
            RadioCommunicationContext context = new RadioContextBuilder
            {
                HandCards = new[] { onlyDiamond, DeckRules.GetCardById(ClubThreeCardId) },
                CardToCommunicate = onlyDiamond,
                SelectedPosition = RadioTokenPosition.Only
            }.Build();

            RadioCommunicationValidationResult result = RadioCommunicationRules.ValidateCommunication(context);

            Assert.That(result.ResolvedPosition, Is.EqualTo(RadioTokenPosition.Only));
        }

        [Test]
        public void ValidateCommunication_SingleCardOfSuitWithOnlyPosition_ReturnsNoneRejectionReason()
        {
            Card onlyDiamond = DeckRules.GetCardById(DiamondFourCardId);
            RadioCommunicationContext context = new RadioContextBuilder
            {
                HandCards = new[] { onlyDiamond, DeckRules.GetCardById(ClubThreeCardId) },
                CardToCommunicate = onlyDiamond,
                SelectedPosition = RadioTokenPosition.Only
            }.Build();

            RadioCommunicationValidationResult result = RadioCommunicationRules.ValidateCommunication(context);

            Assert.That(result.RejectionReason, Is.EqualTo(RadioCommunicationRejectionReason.None));
        }

        [TestCase(RadioTokenPosition.None)]
        [TestCase(RadioTokenPosition.Highest)]
        [TestCase(RadioTokenPosition.Lowest)]
        [TestCase(RadioTokenPosition.Interference)]
        public void ValidateCommunication_SingleCardOfSuitWithWrongPosition_ReturnsInvalidTokenPositionForCard(
            RadioTokenPosition selectedPosition)
        {
            Card onlyDiamond = DeckRules.GetCardById(DiamondFourCardId);
            RadioCommunicationContext context = new RadioContextBuilder
            {
                HandCards = new[] { onlyDiamond, DeckRules.GetCardById(ClubThreeCardId) },
                CardToCommunicate = onlyDiamond,
                SelectedPosition = selectedPosition
            }.Build();

            RadioCommunicationValidationResult result = RadioCommunicationRules.ValidateCommunication(context);

            Assert.That(result.RejectionReason,
                Is.EqualTo(RadioCommunicationRejectionReason.InvalidTokenPositionForCard));
        }

        [Test]
        public void ValidateCommunication_HighestCardInSuitWithHighestPosition_IsValid()
        {
            Card highestDiamond = DeckRules.GetCardById(DiamondEightCardId);
            RadioCommunicationContext context = new RadioContextBuilder
            {
                HandCards = CreateDiamondSpreadHand(),
                CardToCommunicate = highestDiamond,
                SelectedPosition = RadioTokenPosition.Highest
            }.Build();

            RadioCommunicationValidationResult result = RadioCommunicationRules.ValidateCommunication(context);

            Assert.That(result.IsValid, Is.True);
        }

        [Test]
        public void ValidateCommunication_HighestCardInSuitWithHighestPosition_ResolvesHighestPosition()
        {
            Card highestDiamond = DeckRules.GetCardById(DiamondEightCardId);
            RadioCommunicationContext context = new RadioContextBuilder
            {
                HandCards = CreateDiamondSpreadHand(),
                CardToCommunicate = highestDiamond,
                SelectedPosition = RadioTokenPosition.Highest
            }.Build();

            RadioCommunicationValidationResult result = RadioCommunicationRules.ValidateCommunication(context);

            Assert.That(result.ResolvedPosition, Is.EqualTo(RadioTokenPosition.Highest));
        }

        [TestCase(RadioTokenPosition.Lowest)]
        [TestCase(RadioTokenPosition.Only)]
        [TestCase(RadioTokenPosition.Interference)]
        public void ValidateCommunication_HighestCardInSuitWithWrongPosition_ReturnsInvalidTokenPositionForCard(
            RadioTokenPosition selectedPosition)
        {
            Card highestDiamond = DeckRules.GetCardById(DiamondEightCardId);
            RadioCommunicationContext context = new RadioContextBuilder
            {
                HandCards = CreateDiamondSpreadHand(),
                CardToCommunicate = highestDiamond,
                SelectedPosition = selectedPosition
            }.Build();

            RadioCommunicationValidationResult result = RadioCommunicationRules.ValidateCommunication(context);

            Assert.That(result.RejectionReason,
                Is.EqualTo(RadioCommunicationRejectionReason.InvalidTokenPositionForCard));
        }

        [Test]
        public void ValidateCommunication_LowestCardInSuitWithLowestPosition_IsValid()
        {
            Card lowestDiamond = DeckRules.GetCardById(DiamondTwoCardId);
            RadioCommunicationContext context = new RadioContextBuilder
            {
                HandCards = CreateDiamondSpreadHand(),
                CardToCommunicate = lowestDiamond,
                SelectedPosition = RadioTokenPosition.Lowest
            }.Build();

            RadioCommunicationValidationResult result = RadioCommunicationRules.ValidateCommunication(context);

            Assert.That(result.IsValid, Is.True);
        }

        [Test]
        public void ValidateCommunication_LowestCardInSuitWithLowestPosition_ResolvesLowestPosition()
        {
            Card lowestDiamond = DeckRules.GetCardById(DiamondTwoCardId);
            RadioCommunicationContext context = new RadioContextBuilder
            {
                HandCards = CreateDiamondSpreadHand(),
                CardToCommunicate = lowestDiamond,
                SelectedPosition = RadioTokenPosition.Lowest
            }.Build();

            RadioCommunicationValidationResult result = RadioCommunicationRules.ValidateCommunication(context);

            Assert.That(result.ResolvedPosition, Is.EqualTo(RadioTokenPosition.Lowest));
        }

        [TestCase(RadioTokenPosition.Highest)]
        [TestCase(RadioTokenPosition.Only)]
        [TestCase(RadioTokenPosition.Interference)]
        public void ValidateCommunication_LowestCardInSuitWithWrongPosition_ReturnsInvalidTokenPositionForCard(
            RadioTokenPosition selectedPosition)
        {
            Card lowestDiamond = DeckRules.GetCardById(DiamondTwoCardId);
            RadioCommunicationContext context = new RadioContextBuilder
            {
                HandCards = CreateDiamondSpreadHand(),
                CardToCommunicate = lowestDiamond,
                SelectedPosition = selectedPosition
            }.Build();

            RadioCommunicationValidationResult result = RadioCommunicationRules.ValidateCommunication(context);

            Assert.That(result.RejectionReason,
                Is.EqualTo(RadioCommunicationRejectionReason.InvalidTokenPositionForCard));
        }

        [TestCase(RadioTokenPosition.Highest)]
        [TestCase(RadioTokenPosition.Lowest)]
        [TestCase(RadioTokenPosition.Only)]
        [TestCase(RadioTokenPosition.Interference)]
        public void ValidateCommunication_MiddleCardInSuit_ReturnsInvalidTokenPositionForCard(
            RadioTokenPosition selectedPosition)
        {
            Card middleDiamond = DeckRules.GetCardById(DiamondFiveCardId);
            RadioCommunicationContext context = new RadioContextBuilder
            {
                HandCards = CreateDiamondSpreadHand(),
                CardToCommunicate = middleDiamond,
                SelectedPosition = selectedPosition
            }.Build();

            RadioCommunicationValidationResult result = RadioCommunicationRules.ValidateCommunication(context);

            Assert.That(result.RejectionReason,
                Is.EqualTo(RadioCommunicationRejectionReason.InvalidTokenPositionForCard));
        }

        [TestCase(DiamondTwoCardId)]
        [TestCase(DiamondEightCardId)]
        [TestCase(ClubThreeCardId)]
        public void ValidateCommunication_InterferenceModeWithEligibleCardAndInterferencePosition_IsValid(int cardId)
        {
            Card candidateCard = DeckRules.GetCardById(cardId);
            RadioCommunicationContext context = new RadioContextBuilder
            {
                CommunicationRule = CommunicationRuleType.Interference,
                HandCards = CreateDiamondSpreadHand(),
                CardToCommunicate = candidateCard,
                SelectedPosition = RadioTokenPosition.Interference
            }.Build();

            RadioCommunicationValidationResult result = RadioCommunicationRules.ValidateCommunication(context);

            Assert.That(result.IsValid, Is.True);
        }

        [Test]
        public void ValidateCommunication_InterferenceModeWithEligibleCard_ResolvesInterferencePosition()
        {
            Card candidateCard = DeckRules.GetCardById(DiamondEightCardId);
            RadioCommunicationContext context = new RadioContextBuilder
            {
                CommunicationRule = CommunicationRuleType.Interference,
                HandCards = CreateDiamondSpreadHand(),
                CardToCommunicate = candidateCard,
                SelectedPosition = RadioTokenPosition.Interference
            }.Build();

            RadioCommunicationValidationResult result = RadioCommunicationRules.ValidateCommunication(context);

            Assert.That(result.ResolvedPosition, Is.EqualTo(RadioTokenPosition.Interference));
        }

        [TestCase(RadioTokenPosition.Highest)]
        [TestCase(RadioTokenPosition.Lowest)]
        [TestCase(RadioTokenPosition.Only)]
        public void ValidateCommunication_InterferenceModeWithNonInterferencePosition_RejectsTokenPosition(
            RadioTokenPosition selectedPosition)
        {
            Card candidateCard = DeckRules.GetCardById(DiamondEightCardId);
            RadioCommunicationContext context = new RadioContextBuilder
            {
                CommunicationRule = CommunicationRuleType.Interference,
                HandCards = CreateDiamondSpreadHand(),
                CardToCommunicate = candidateCard,
                SelectedPosition = selectedPosition
            }.Build();

            RadioCommunicationValidationResult result = RadioCommunicationRules.ValidateCommunication(context);

            Assert.That(result.RejectionReason,
                Is.EqualTo(RadioCommunicationRejectionReason.InvalidTokenPositionForCard));
        }

        [Test]
        public void ValidateCommunication_InterferenceModeWithMiddleCard_ReturnsInvalidTokenPositionForCard()
        {
            Card middleDiamond = DeckRules.GetCardById(DiamondFiveCardId);
            RadioCommunicationContext context = new RadioContextBuilder
            {
                CommunicationRule = CommunicationRuleType.Interference,
                HandCards = CreateDiamondSpreadHand(),
                CardToCommunicate = middleDiamond,
                SelectedPosition = RadioTokenPosition.Interference
            }.Build();

            RadioCommunicationValidationResult result = RadioCommunicationRules.ValidateCommunication(context);

            Assert.That(result.RejectionReason,
                Is.EqualTo(RadioCommunicationRejectionReason.InvalidTokenPositionForCard));
        }

        [Test]
        public void GetValidPositionsForCard_NullHandCards_ReturnsEmptyCollection()
        {
            IReadOnlyList<RadioTokenPosition> positions = RadioCommunicationRules.GetValidPositionsForCard(null,
                DeckRules.GetCardById(DiamondTwoCardId), CommunicationRuleType.Standard);

            Assert.That(positions, Is.Empty);
        }

        [Test]
        public void GetValidPositionsForCard_NullCandidateCard_ReturnsEmptyCollection()
        {
            IReadOnlyList<RadioTokenPosition> positions = RadioCommunicationRules.GetValidPositionsForCard(
                CreateDiamondSpreadHand(), null, CommunicationRuleType.Standard);

            Assert.That(positions, Is.Empty);
        }

        [Test]
        public void GetValidPositionsForCard_SpecialCardInHand_ReturnsEmptyCollection()
        {
            Card specialCard = DeckRules.GetCardById(SpecialSpadeCardId);
            Card[] hand = { DeckRules.GetCardById(DiamondTwoCardId), specialCard };

            IReadOnlyList<RadioTokenPosition> positions = RadioCommunicationRules.GetValidPositionsForCard(hand,
                specialCard, CommunicationRuleType.Standard);

            Assert.That(positions, Is.Empty);
        }

        [Test]
        public void GetValidPositionsForCard_CardNotInHand_ReturnsEmptyCollection()
        {
            IReadOnlyList<RadioTokenPosition> positions = RadioCommunicationRules.GetValidPositionsForCard(
                CreateDiamondSpreadHand(), DeckRules.GetCardById(HeartOneCardId), CommunicationRuleType.Standard);

            Assert.That(positions, Is.Empty);
        }

        [Test]
        public void GetValidPositionsForCard_SingleCardOfSuitInStandardMode_ReturnsOnly()
        {
            Card singleClub = DeckRules.GetCardById(ClubThreeCardId);

            IReadOnlyList<RadioTokenPosition> positions = RadioCommunicationRules.GetValidPositionsForCard(
                CreateDiamondSpreadHand(), singleClub, CommunicationRuleType.Standard);

            Assert.That(positions, Is.EqualTo(new[] { RadioTokenPosition.Only }));
        }

        [Test]
        public void GetValidPositionsForCard_HighestCardInSuitInStandardMode_ReturnsHighest()
        {
            Card highestDiamond = DeckRules.GetCardById(DiamondEightCardId);

            IReadOnlyList<RadioTokenPosition> positions = RadioCommunicationRules.GetValidPositionsForCard(
                CreateDiamondSpreadHand(), highestDiamond, CommunicationRuleType.Standard);

            Assert.That(positions, Is.EqualTo(new[] { RadioTokenPosition.Highest }));
        }

        [Test]
        public void GetValidPositionsForCard_LowestCardInSuitInStandardMode_ReturnsLowest()
        {
            Card lowestDiamond = DeckRules.GetCardById(DiamondTwoCardId);

            IReadOnlyList<RadioTokenPosition> positions = RadioCommunicationRules.GetValidPositionsForCard(
                CreateDiamondSpreadHand(), lowestDiamond, CommunicationRuleType.Standard);

            Assert.That(positions, Is.EqualTo(new[] { RadioTokenPosition.Lowest }));
        }

        [Test]
        public void GetValidPositionsForCard_MiddleCardInSuitInStandardMode_ReturnsEmptyCollection()
        {
            Card middleDiamond = DeckRules.GetCardById(DiamondFiveCardId);

            IReadOnlyList<RadioTokenPosition> positions = RadioCommunicationRules.GetValidPositionsForCard(
                CreateDiamondSpreadHand(), middleDiamond, CommunicationRuleType.Standard);

            Assert.That(positions, Is.Empty);
        }

        [TestCase(DiamondTwoCardId)]
        [TestCase(DiamondEightCardId)]
        [TestCase(ClubThreeCardId)]
        public void GetValidPositionsForCard_EligibleCardInInterferenceMode_ReturnsInterference(int cardId)
        {
            Card candidateCard = DeckRules.GetCardById(cardId);

            IReadOnlyList<RadioTokenPosition> positions = RadioCommunicationRules.GetValidPositionsForCard(
                CreateDiamondSpreadHand(), candidateCard, CommunicationRuleType.Interference);

            Assert.That(positions, Is.EqualTo(new[] { RadioTokenPosition.Interference }));
        }

        [Test]
        public void GetValidPositionsForCard_MiddleCardInInterferenceMode_ReturnsEmptyCollection()
        {
            Card middleDiamond = DeckRules.GetCardById(DiamondFiveCardId);

            IReadOnlyList<RadioTokenPosition> positions = RadioCommunicationRules.GetValidPositionsForCard(
                CreateDiamondSpreadHand(), middleDiamond, CommunicationRuleType.Interference);

            Assert.That(positions, Is.Empty);
        }

        private static Card[] CreateDiamondSpreadHand()
        {
            return new[]
            {
                DeckRules.GetCardById(DiamondTwoCardId), DeckRules.GetCardById(DiamondFiveCardId),
                DeckRules.GetCardById(DiamondEightCardId), DeckRules.GetCardById(ClubThreeCardId)
            };
        }

        private sealed class RadioContextBuilder
        {
            public int CurrentTrickNumber { get; set; } = TrickOne;
            public bool IsTrickInProgress { get; set; }
            public bool HasCommunicatedThisAttempt { get; set; }
            public bool IsSilencedByCaptain { get; set; }
            public CommunicationRuleType CommunicationRule { get; set; } = CommunicationRuleType.Standard;
            public IReadOnlyList<Card> HandCards { get; set; } = new[] { DeckRules.GetCardById(ClubThreeCardId) };
            public Card CardToCommunicate { get; set; } = DeckRules.GetCardById(ClubThreeCardId);
            public RadioTokenPosition SelectedPosition { get; set; } = RadioTokenPosition.Only;

            public RadioCommunicationContext Build()
            {
                return new RadioCommunicationContext
                {
                    CurrentTrickNumber = CurrentTrickNumber,
                    IsTrickInProgress = IsTrickInProgress,
                    HasCommunicatedThisAttempt = HasCommunicatedThisAttempt,
                    IsSilencedByCaptain = IsSilencedByCaptain,
                    CommunicationRule = CommunicationRule,
                    HandCards = HandCards,
                    CardToCommunicate = CardToCommunicate,
                    SelectedPosition = SelectedPosition
                };
            }
        }
    }
}
