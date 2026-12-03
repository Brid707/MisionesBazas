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
        [TestCase(CommunicationRuleType.Standard, 1)]
        [TestCase(CommunicationRuleType.Interference, 1)]
        [TestCase(CommunicationRuleType.DisruptionUntilTrick2, 2)]
        [TestCase(CommunicationRuleType.DisruptionUntilTrick2, 3)]
        [TestCase(CommunicationRuleType.DisruptionUntilTrick3, 3)]
        [TestCase(CommunicationRuleType.DisruptionUntilTrick3, 4)]
        public void GetAvailabilityRejection_AllowedTrickAndState_ReturnsNone(
            CommunicationRuleType communicationRule,
            int currentTrickNumber)
        {
            RadioCommunicationContext context = CreateContext(
                communicationRule: communicationRule,
                currentTrickNumber: currentTrickNumber);

            RadioCommunicationRejectionReason reason = RadioCommunicationRules.GetAvailabilityRejection(context);

            Assert.That(reason, Is.EqualTo(RadioCommunicationRejectionReason.None));
        }

        [TestCase(CommunicationRuleType.DisruptionUntilTrick2, 0)]
        [TestCase(CommunicationRuleType.DisruptionUntilTrick2, 1)]
        [TestCase(CommunicationRuleType.DisruptionUntilTrick3, 1)]
        [TestCase(CommunicationRuleType.DisruptionUntilTrick3, 2)]
        public void GetAvailabilityRejection_DisruptedTrick_ReturnsDisruptedUntilTrick(
            CommunicationRuleType communicationRule,
            int currentTrickNumber)
        {
            RadioCommunicationContext context = CreateContext(
                communicationRule: communicationRule,
                currentTrickNumber: currentTrickNumber);

            RadioCommunicationRejectionReason reason = RadioCommunicationRules.GetAvailabilityRejection(context);

            Assert.That(reason, Is.EqualTo(RadioCommunicationRejectionReason.DisruptedUntilTrick));
        }

        [Test]
        public void GetAvailabilityRejection_TrickInProgress_ReturnsCannotCommunicateDuringActiveTrick()
        {
            RadioCommunicationContext context = CreateContext(isTrickInProgress: true);

            RadioCommunicationRejectionReason reason = RadioCommunicationRules.GetAvailabilityRejection(context);

            Assert.That(reason, Is.EqualTo(RadioCommunicationRejectionReason.CannotCommunicateDuringActiveTrick));
        }

        [Test]
        public void GetAvailabilityRejection_SilencedByCaptain_ReturnsSilencedByCaptain()
        {
            RadioCommunicationContext context = CreateContext(isSilencedByCaptain: true);

            RadioCommunicationRejectionReason reason = RadioCommunicationRules.GetAvailabilityRejection(context);

            Assert.That(reason, Is.EqualTo(RadioCommunicationRejectionReason.SilencedByCaptain));
        }

        [Test]
        public void GetAvailabilityRejection_AlreadyCommunicated_ReturnsAlreadyCommunicatedThisAttempt()
        {
            RadioCommunicationContext context = CreateContext(hasCommunicatedThisAttempt: true);

            RadioCommunicationRejectionReason reason = RadioCommunicationRules.GetAvailabilityRejection(context);

            Assert.That(reason, Is.EqualTo(RadioCommunicationRejectionReason.AlreadyCommunicatedThisAttempt));
        }

        [Test]
        public void GetAvailabilityRejection_DisruptedAndTrickInProgress_PrioritizesActiveTrick()
        {
            RadioCommunicationContext context = CreateContext(
                communicationRule: CommunicationRuleType.DisruptionUntilTrick3,
                currentTrickNumber: 1,
                isTrickInProgress: true);

            RadioCommunicationRejectionReason reason = RadioCommunicationRules.GetAvailabilityRejection(context);

            Assert.That(reason, Is.EqualTo(RadioCommunicationRejectionReason.CannotCommunicateDuringActiveTrick));
        }

        [Test]
        public void GetAvailabilityRejection_TrickInProgressAndSilenced_PrioritizesSilencedByCaptain()
        {
            RadioCommunicationContext context = CreateContext(
                isTrickInProgress: true,
                isSilencedByCaptain: true);

            RadioCommunicationRejectionReason reason = RadioCommunicationRules.GetAvailabilityRejection(context);

            Assert.That(reason, Is.EqualTo(RadioCommunicationRejectionReason.SilencedByCaptain));
        }

        [Test]
        public void GetAvailabilityRejection_AllAvailabilityFlagsSet_PrioritizesAlreadyCommunicated()
        {
            RadioCommunicationContext context = CreateContext(
                communicationRule: CommunicationRuleType.DisruptionUntilTrick3,
                currentTrickNumber: 1,
                isTrickInProgress: true,
                isSilencedByCaptain: true,
                hasCommunicatedThisAttempt: true);

            RadioCommunicationRejectionReason reason = RadioCommunicationRules.GetAvailabilityRejection(context);

            Assert.That(reason, Is.EqualTo(RadioCommunicationRejectionReason.AlreadyCommunicatedThisAttempt));
        }

        [Test]
        public void ValidateCommunication_AvailabilityBlocked_IsNotValid()
        {
            RadioCommunicationContext context = CreateContext(isTrickInProgress: true);

            RadioCommunicationValidationResult result = RadioCommunicationRules.ValidateCommunication(context);

            Assert.That(result.IsValid, Is.False);
        }

        [Test]
        public void ValidateCommunication_AvailabilityBlocked_ReturnsNoneResolvedPosition()
        {
            RadioCommunicationContext context = CreateContext(isTrickInProgress: true);

            RadioCommunicationValidationResult result = RadioCommunicationRules.ValidateCommunication(context);

            Assert.That(result.ResolvedPosition, Is.EqualTo(RadioTokenPosition.None));
        }

        [Test]
        public void ValidateCommunication_AvailabilityBlocked_PropagatesAvailabilityReason()
        {
            RadioCommunicationContext context = CreateContext(isSilencedByCaptain: true);

            RadioCommunicationValidationResult result = RadioCommunicationRules.ValidateCommunication(context);

            Assert.That(result.RejectionReason, Is.EqualTo(RadioCommunicationRejectionReason.SilencedByCaptain));
        }

        [Test]
        public void ValidateCommunication_NullCardToCommunicate_ReturnsCardNotInHand()
        {
            RadioCommunicationContext context = new RadioCommunicationContext
            {
                CurrentTrickNumber = 1,
                CommunicationRule = CommunicationRuleType.Standard,
                HandCards = new[] { DeckRules.GetCardById(5) },
                CardToCommunicate = null,
                SelectedPosition = RadioTokenPosition.Only
            };

            RadioCommunicationValidationResult result = RadioCommunicationRules.ValidateCommunication(context);

            Assert.That(result.RejectionReason, Is.EqualTo(RadioCommunicationRejectionReason.CardNotInHand));
        }

        [Test]
        public void ValidateCommunication_NullHandCards_ReturnsCardNotInHand()
        {
            RadioCommunicationContext context = new RadioCommunicationContext
            {
                CurrentTrickNumber = 1,
                CommunicationRule = CommunicationRuleType.Standard,
                HandCards = null,
                CardToCommunicate = DeckRules.GetCardById(5),
                SelectedPosition = RadioTokenPosition.Only
            };

            RadioCommunicationValidationResult result = RadioCommunicationRules.ValidateCommunication(context);

            Assert.That(result.RejectionReason, Is.EqualTo(RadioCommunicationRejectionReason.CardNotInHand));
        }

        [Test]
        public void ValidateCommunication_CardMissingFromHand_ReturnsCardNotInHand()
        {
            RadioCommunicationContext context = CreateContext(
                handCards: new[] { DeckRules.GetCardById(2), DeckRules.GetCardById(10) },
                cardToCommunicate: DeckRules.GetCardById(5));

            RadioCommunicationValidationResult result = RadioCommunicationRules.ValidateCommunication(context);

            Assert.That(result.RejectionReason, Is.EqualTo(RadioCommunicationRejectionReason.CardNotInHand));
        }

        [Test]
        public void ValidateCommunication_SpecialCardInHand_ReturnsSpecialCardNotAllowed()
        {
            Card specialCard = DeckRules.GetCardById(37);
            RadioCommunicationContext context = CreateContext(
                handCards: new[] { DeckRules.GetCardById(2), specialCard },
                cardToCommunicate: specialCard,
                selectedPosition: RadioTokenPosition.Only);

            RadioCommunicationValidationResult result = RadioCommunicationRules.ValidateCommunication(context);

            Assert.That(result.RejectionReason, Is.EqualTo(RadioCommunicationRejectionReason.SpecialCardNotAllowed));
        }

        [Test]
        public void ValidateCommunication_SingleCardOfSuitWithOnlyPosition_IsValid()
        {
            Card onlyDiamond = DeckRules.GetCardById(4);
            RadioCommunicationContext context = CreateContext(
                handCards: new[] { onlyDiamond, DeckRules.GetCardById(12) },
                cardToCommunicate: onlyDiamond,
                selectedPosition: RadioTokenPosition.Only);

            RadioCommunicationValidationResult result = RadioCommunicationRules.ValidateCommunication(context);

            Assert.That(result.IsValid, Is.True);
        }

        [Test]
        public void ValidateCommunication_SingleCardOfSuitWithOnlyPosition_ResolvesOnlyPosition()
        {
            Card onlyDiamond = DeckRules.GetCardById(4);
            RadioCommunicationContext context = CreateContext(
                handCards: new[] { onlyDiamond, DeckRules.GetCardById(12) },
                cardToCommunicate: onlyDiamond,
                selectedPosition: RadioTokenPosition.Only);

            RadioCommunicationValidationResult result = RadioCommunicationRules.ValidateCommunication(context);

            Assert.That(result.ResolvedPosition, Is.EqualTo(RadioTokenPosition.Only));
        }

        [Test]
        public void ValidateCommunication_SingleCardOfSuitWithOnlyPosition_ReturnsNoneRejectionReason()
        {
            Card onlyDiamond = DeckRules.GetCardById(4);
            RadioCommunicationContext context = CreateContext(
                handCards: new[] { onlyDiamond, DeckRules.GetCardById(12) },
                cardToCommunicate: onlyDiamond,
                selectedPosition: RadioTokenPosition.Only);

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
            Card onlyDiamond = DeckRules.GetCardById(4);
            RadioCommunicationContext context = CreateContext(
                handCards: new[] { onlyDiamond, DeckRules.GetCardById(12) },
                cardToCommunicate: onlyDiamond,
                selectedPosition: selectedPosition);

            RadioCommunicationValidationResult result = RadioCommunicationRules.ValidateCommunication(context);

            Assert.That(
                result.RejectionReason,
                Is.EqualTo(RadioCommunicationRejectionReason.InvalidTokenPositionForCard));
        }

        [Test]
        public void ValidateCommunication_HighestCardInSuitWithHighestPosition_IsValid()
        {
            Card highestDiamond = DeckRules.GetCardById(8);
            RadioCommunicationContext context = CreateContext(
                handCards: CreateDiamondSpreadHand(),
                cardToCommunicate: highestDiamond,
                selectedPosition: RadioTokenPosition.Highest);

            RadioCommunicationValidationResult result = RadioCommunicationRules.ValidateCommunication(context);

            Assert.That(result.IsValid, Is.True);
        }

        [Test]
        public void ValidateCommunication_HighestCardInSuitWithHighestPosition_ResolvesHighestPosition()
        {
            Card highestDiamond = DeckRules.GetCardById(8);
            RadioCommunicationContext context = CreateContext(
                handCards: CreateDiamondSpreadHand(),
                cardToCommunicate: highestDiamond,
                selectedPosition: RadioTokenPosition.Highest);

            RadioCommunicationValidationResult result = RadioCommunicationRules.ValidateCommunication(context);

            Assert.That(result.ResolvedPosition, Is.EqualTo(RadioTokenPosition.Highest));
        }

        [TestCase(RadioTokenPosition.Lowest)]
        [TestCase(RadioTokenPosition.Only)]
        [TestCase(RadioTokenPosition.Interference)]
        public void ValidateCommunication_HighestCardInSuitWithWrongPosition_ReturnsInvalidTokenPositionForCard(
            RadioTokenPosition selectedPosition)
        {
            Card highestDiamond = DeckRules.GetCardById(8);
            RadioCommunicationContext context = CreateContext(
                handCards: CreateDiamondSpreadHand(),
                cardToCommunicate: highestDiamond,
                selectedPosition: selectedPosition);

            RadioCommunicationValidationResult result = RadioCommunicationRules.ValidateCommunication(context);

            Assert.That(
                result.RejectionReason,
                Is.EqualTo(RadioCommunicationRejectionReason.InvalidTokenPositionForCard));
        }

        [Test]
        public void ValidateCommunication_LowestCardInSuitWithLowestPosition_IsValid()
        {
            Card lowestDiamond = DeckRules.GetCardById(2);
            RadioCommunicationContext context = CreateContext(
                handCards: CreateDiamondSpreadHand(),
                cardToCommunicate: lowestDiamond,
                selectedPosition: RadioTokenPosition.Lowest);

            RadioCommunicationValidationResult result = RadioCommunicationRules.ValidateCommunication(context);

            Assert.That(result.IsValid, Is.True);
        }

        [Test]
        public void ValidateCommunication_LowestCardInSuitWithLowestPosition_ResolvesLowestPosition()
        {
            Card lowestDiamond = DeckRules.GetCardById(2);
            RadioCommunicationContext context = CreateContext(
                handCards: CreateDiamondSpreadHand(),
                cardToCommunicate: lowestDiamond,
                selectedPosition: RadioTokenPosition.Lowest);

            RadioCommunicationValidationResult result = RadioCommunicationRules.ValidateCommunication(context);

            Assert.That(result.ResolvedPosition, Is.EqualTo(RadioTokenPosition.Lowest));
        }

        [TestCase(RadioTokenPosition.Highest)]
        [TestCase(RadioTokenPosition.Only)]
        [TestCase(RadioTokenPosition.Interference)]
        public void ValidateCommunication_LowestCardInSuitWithWrongPosition_ReturnsInvalidTokenPositionForCard(
            RadioTokenPosition selectedPosition)
        {
            Card lowestDiamond = DeckRules.GetCardById(2);
            RadioCommunicationContext context = CreateContext(
                handCards: CreateDiamondSpreadHand(),
                cardToCommunicate: lowestDiamond,
                selectedPosition: selectedPosition);

            RadioCommunicationValidationResult result = RadioCommunicationRules.ValidateCommunication(context);

            Assert.That(
                result.RejectionReason,
                Is.EqualTo(RadioCommunicationRejectionReason.InvalidTokenPositionForCard));
        }

        [TestCase(RadioTokenPosition.Highest)]
        [TestCase(RadioTokenPosition.Lowest)]
        [TestCase(RadioTokenPosition.Only)]
        [TestCase(RadioTokenPosition.Interference)]
        public void ValidateCommunication_MiddleCardInSuit_ReturnsInvalidTokenPositionForCard(
            RadioTokenPosition selectedPosition)
        {
            Card middleDiamond = DeckRules.GetCardById(5);
            RadioCommunicationContext context = CreateContext(
                handCards: CreateDiamondSpreadHand(),
                cardToCommunicate: middleDiamond,
                selectedPosition: selectedPosition);

            RadioCommunicationValidationResult result = RadioCommunicationRules.ValidateCommunication(context);

            Assert.That(
                result.RejectionReason,
                Is.EqualTo(RadioCommunicationRejectionReason.InvalidTokenPositionForCard));
        }

        [TestCase(2)]
        [TestCase(8)]
        [TestCase(12)]
        public void ValidateCommunication_InterferenceModeWithEligibleCardAndInterferencePosition_IsValid(int cardId)
        {
            Card candidateCard = DeckRules.GetCardById(cardId);
            RadioCommunicationContext context = CreateContext(
                communicationRule: CommunicationRuleType.Interference,
                handCards: CreateDiamondSpreadHand(),
                cardToCommunicate: candidateCard,
                selectedPosition: RadioTokenPosition.Interference);

            RadioCommunicationValidationResult result = RadioCommunicationRules.ValidateCommunication(context);

            Assert.That(result.IsValid, Is.True);
        }

        [Test]
        public void ValidateCommunication_InterferenceModeWithEligibleCard_ResolvesInterferencePosition()
        {
            Card candidateCard = DeckRules.GetCardById(8);
            RadioCommunicationContext context = CreateContext(
                communicationRule: CommunicationRuleType.Interference,
                handCards: CreateDiamondSpreadHand(),
                cardToCommunicate: candidateCard,
                selectedPosition: RadioTokenPosition.Interference);

            RadioCommunicationValidationResult result = RadioCommunicationRules.ValidateCommunication(context);

            Assert.That(result.ResolvedPosition, Is.EqualTo(RadioTokenPosition.Interference));
        }

        [TestCase(RadioTokenPosition.Highest)]
        [TestCase(RadioTokenPosition.Lowest)]
        [TestCase(RadioTokenPosition.Only)]
        public void ValidateCommunication_InterferenceModeWithNonInterferencePosition_RejectsTokenPosition(
            RadioTokenPosition selectedPosition)
        {
            Card candidateCard = DeckRules.GetCardById(8);
            RadioCommunicationContext context = CreateContext(
                communicationRule: CommunicationRuleType.Interference,
                handCards: CreateDiamondSpreadHand(),
                cardToCommunicate: candidateCard,
                selectedPosition: selectedPosition);

            RadioCommunicationValidationResult result = RadioCommunicationRules.ValidateCommunication(context);

            Assert.That(
                result.RejectionReason,
                Is.EqualTo(RadioCommunicationRejectionReason.InvalidTokenPositionForCard));
        }

        [Test]
        public void ValidateCommunication_InterferenceModeWithMiddleCard_ReturnsInvalidTokenPositionForCard()
        {
            Card middleDiamond = DeckRules.GetCardById(5);
            RadioCommunicationContext context = CreateContext(
                communicationRule: CommunicationRuleType.Interference,
                handCards: CreateDiamondSpreadHand(),
                cardToCommunicate: middleDiamond,
                selectedPosition: RadioTokenPosition.Interference);

            RadioCommunicationValidationResult result = RadioCommunicationRules.ValidateCommunication(context);

            Assert.That(
                result.RejectionReason,
                Is.EqualTo(RadioCommunicationRejectionReason.InvalidTokenPositionForCard));
        }

        [Test]
        public void GetValidPositionsForCard_NullHandCards_ReturnsEmptyCollection()
        {
            IReadOnlyList<RadioTokenPosition> positions = RadioCommunicationRules.GetValidPositionsForCard(
                null,
                DeckRules.GetCardById(2),
                CommunicationRuleType.Standard);

            Assert.That(positions, Is.Empty);
        }

        [Test]
        public void GetValidPositionsForCard_NullCandidateCard_ReturnsEmptyCollection()
        {
            IReadOnlyList<RadioTokenPosition> positions = RadioCommunicationRules.GetValidPositionsForCard(
                CreateDiamondSpreadHand(),
                null,
                CommunicationRuleType.Standard);

            Assert.That(positions, Is.Empty);
        }

        [Test]
        public void GetValidPositionsForCard_SpecialCardInHand_ReturnsEmptyCollection()
        {
            Card specialCard = DeckRules.GetCardById(37);
            Card[] hand = { DeckRules.GetCardById(2), specialCard };

            IReadOnlyList<RadioTokenPosition> positions = RadioCommunicationRules.GetValidPositionsForCard(
                hand,
                specialCard,
                CommunicationRuleType.Standard);

            Assert.That(positions, Is.Empty);
        }

        [Test]
        public void GetValidPositionsForCard_CardNotInHand_ReturnsEmptyCollection()
        {
            IReadOnlyList<RadioTokenPosition> positions = RadioCommunicationRules.GetValidPositionsForCard(
                CreateDiamondSpreadHand(),
                DeckRules.GetCardById(19),
                CommunicationRuleType.Standard);

            Assert.That(positions, Is.Empty);
        }

        [Test]
        public void GetValidPositionsForCard_SingleCardOfSuitInStandardMode_ReturnsOnly()
        {
            Card singleClub = DeckRules.GetCardById(12);

            IReadOnlyList<RadioTokenPosition> positions = RadioCommunicationRules.GetValidPositionsForCard(
                CreateDiamondSpreadHand(),
                singleClub,
                CommunicationRuleType.Standard);

            Assert.That(positions, Is.EqualTo(new[] { RadioTokenPosition.Only }));
        }

        [Test]
        public void GetValidPositionsForCard_HighestCardInSuitInStandardMode_ReturnsHighest()
        {
            Card highestDiamond = DeckRules.GetCardById(8);

            IReadOnlyList<RadioTokenPosition> positions = RadioCommunicationRules.GetValidPositionsForCard(
                CreateDiamondSpreadHand(),
                highestDiamond,
                CommunicationRuleType.Standard);

            Assert.That(positions, Is.EqualTo(new[] { RadioTokenPosition.Highest }));
        }

        [Test]
        public void GetValidPositionsForCard_LowestCardInSuitInStandardMode_ReturnsLowest()
        {
            Card lowestDiamond = DeckRules.GetCardById(2);

            IReadOnlyList<RadioTokenPosition> positions = RadioCommunicationRules.GetValidPositionsForCard(
                CreateDiamondSpreadHand(),
                lowestDiamond,
                CommunicationRuleType.Standard);

            Assert.That(positions, Is.EqualTo(new[] { RadioTokenPosition.Lowest }));
        }

        [Test]
        public void GetValidPositionsForCard_MiddleCardInSuitInStandardMode_ReturnsEmptyCollection()
        {
            Card middleDiamond = DeckRules.GetCardById(5);

            IReadOnlyList<RadioTokenPosition> positions = RadioCommunicationRules.GetValidPositionsForCard(
                CreateDiamondSpreadHand(),
                middleDiamond,
                CommunicationRuleType.Standard);

            Assert.That(positions, Is.Empty);
        }

        [TestCase(2)]
        [TestCase(8)]
        [TestCase(12)]
        public void GetValidPositionsForCard_EligibleCardInInterferenceMode_ReturnsInterference(int cardId)
        {
            Card candidateCard = DeckRules.GetCardById(cardId);

            IReadOnlyList<RadioTokenPosition> positions = RadioCommunicationRules.GetValidPositionsForCard(
                CreateDiamondSpreadHand(),
                candidateCard,
                CommunicationRuleType.Interference);

            Assert.That(positions, Is.EqualTo(new[] { RadioTokenPosition.Interference }));
        }

        [Test]
        public void GetValidPositionsForCard_MiddleCardInInterferenceMode_ReturnsEmptyCollection()
        {
            Card middleDiamond = DeckRules.GetCardById(5);

            IReadOnlyList<RadioTokenPosition> positions = RadioCommunicationRules.GetValidPositionsForCard(
                CreateDiamondSpreadHand(),
                middleDiamond,
                CommunicationRuleType.Interference);

            Assert.That(positions, Is.Empty);
        }

        private static Card[] CreateDiamondSpreadHand()
        {
            return new[]
            {
                DeckRules.GetCardById(2),
                DeckRules.GetCardById(5),
                DeckRules.GetCardById(8),
                DeckRules.GetCardById(12)
            };
        }

        private static RadioCommunicationContext CreateContext(
            int currentTrickNumber = 1,
            bool isTrickInProgress = false,
            bool hasCommunicatedThisAttempt = false,
            bool isSilencedByCaptain = false,
            CommunicationRuleType communicationRule = CommunicationRuleType.Standard,
            IReadOnlyList<Card> handCards = null,
            Card cardToCommunicate = null,
            RadioTokenPosition selectedPosition = RadioTokenPosition.Only)
        {
            Card defaultCard = DeckRules.GetCardById(12);
            return new RadioCommunicationContext
            {
                CurrentTrickNumber = currentTrickNumber,
                IsTrickInProgress = isTrickInProgress,
                HasCommunicatedThisAttempt = hasCommunicatedThisAttempt,
                IsSilencedByCaptain = isSilencedByCaptain,
                CommunicationRule = communicationRule,
                HandCards = handCards ?? new[] { defaultCard },
                CardToCommunicate = cardToCommunicate ?? defaultCard,
                SelectedPosition = selectedPosition
            };
        }
    }
}
