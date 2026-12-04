using System.Globalization;
using System.Windows;
using System.Windows.Data;

using NUnit.Framework;
using TrickTakingMissions.Rules.Enums;
using View.Converters;
using ViewModel.Models;

namespace Client.View.Tests.Converters
{
    [TestFixture]
    public sealed class TestsCardAndTokenConverters
    {
        private const string CardBackPath = "/View;component/Assets/Images/Cards/Card_Back_Default.png";
        private const string DiamondOnePath = "/View;component/Assets/Images/Cards/Card_Diamond_One.png";
        private const string ClubNinePath = "/View;component/Assets/Images/Cards/Card_Club_Nine.png";
        private const string HeartFivePath = "/View;component/Assets/Images/Cards/Card_Heart_Five.png";
        private const string SpadeNinePath = "/View;component/Assets/Images/Cards/Card_Spade_Nine.png";
        private const string SpecialSpadePath = "/View;component/Assets/Images/Cards/Card_Spade_King.png";
        private const string SpecialDiamondPath = "/View;component/Assets/Images/Cards/Card_Diamond_King.png";
        private const string ObjectiveDiamondOnePath =
            "/View;component/Assets/Images/Cards/Card_Objective_Diamond_One.png";
        private const string ObjectiveHeartNinePath =
            "/View;component/Assets/Images/Cards/Card_Objective_Heart_Nine.png";
        private const string OrderOneTokenPath = "/View;component/Assets/Images/Icons/Icon_Token_Order_One.png";
        private const string OrderTwoTokenPath = "/View;component/Assets/Images/Icons/Icon_Token_Order_Two.png";
        private const string OrderThreeTokenPath = "/View;component/Assets/Images/Icons/Icon_Token_Order_Three.png";
        private const string OrderFourTokenPath = "/View;component/Assets/Images/Icons/Icon_Token_Order_Four.png";
        private const string OrderFiveTokenPath = "/View;component/Assets/Images/Icons/Icon_Token_Order_Five.png";
        private const string ArrowOneTokenPath = "/View;component/Assets/Images/Icons/Icon_Token_Arrow_One.png";
        private const string ArrowTwoTokenPath = "/View;component/Assets/Images/Icons/Icon_Token_Arrow_Two.png";
        private const string ArrowThreeTokenPath = "/View;component/Assets/Images/Icons/Icon_Token_Arrow_Three.png";
        private const string ArrowFourTokenPath = "/View;component/Assets/Images/Icons/Icon_Token_Arrow_Four.png";
        private const string OmegaTokenPath = "/View;component/Assets/Images/Icons/Icon_Token_Omega.png";
        private const string NonNumericInput = "not-a-card";

        private const int DiamondOneCardId = 1;
        private const int ClubNineCardId = 18;
        private const int HeartFiveCardId = 23;
        private const int HeartNineCardId = 27;
        private const int SpadeNineCardId = 36;
        private const int SpecialSpadeCardId = 37;
        private const int SpecialDiamondCardId = 40;
        private const int ZeroCardId = 0;
        private const int NegativeCardId = -1;
        private const int ExceedingCardId = 41;
        private const int UndefinedTokenValue = 999;

        [TestCase(DiamondOneCardId, DiamondOnePath)]
        [TestCase(ClubNineCardId, ClubNinePath)]
        [TestCase(HeartFiveCardId, HeartFivePath)]
        [TestCase(SpadeNineCardId, SpadeNinePath)]
        [TestCase(SpecialSpadeCardId, SpecialSpadePath)]
        [TestCase(SpecialDiamondCardId, SpecialDiamondPath)]
        public void CardIdConvert_ValidCardId_ReturnsPackagedCardPath(int cardId, string expectedPath)
        {
            CardIdToImagePathConverter converter = new CardIdToImagePathConverter();

            object resolvedPath = converter.Convert(cardId, typeof(string), null, CultureInfo.InvariantCulture);

            Assert.That(resolvedPath, Is.EqualTo(expectedPath));
        }

        [TestCase(ZeroCardId)]
        [TestCase(NegativeCardId)]
        [TestCase(ExceedingCardId)]
        public void CardIdConvert_OutOfRangeCardId_ReturnsCardBackPath(int cardId)
        {
            CardIdToImagePathConverter converter = new CardIdToImagePathConverter();

            object resolvedPath = converter.Convert(cardId, typeof(string), null, CultureInfo.InvariantCulture);

            Assert.That(resolvedPath, Is.EqualTo(CardBackPath));
        }

        [TestCase(null)]
        [TestCase(NonNumericInput)]
        public void CardIdConvert_NonIntegerInput_ReturnsCardBackPath(object input)
        {
            CardIdToImagePathConverter converter = new CardIdToImagePathConverter();

            object resolvedPath = converter.Convert(input, typeof(string), null, CultureInfo.InvariantCulture);

            Assert.That(resolvedPath, Is.EqualTo(CardBackPath));
        }

        [Test]
        public void CardIdConvertBack_AnyValue_ReturnsDoNothing()
        {
            CardIdToImagePathConverter converter = new CardIdToImagePathConverter();

            object result = converter.ConvertBack(DiamondOnePath, typeof(int), null, CultureInfo.InvariantCulture);

            Assert.That(result, Is.EqualTo(Binding.DoNothing));
        }

        [TestCase(DiamondOneCardId, ObjectiveDiamondOnePath)]
        [TestCase(HeartNineCardId, ObjectiveHeartNinePath)]
        public void ObjectiveCardConvert_ValidNormalCardId_ReturnsObjectiveArtworkPath(int cardId, string expectedPath)
        {
            MissionObjectiveCardIdToImagePathConverter converter = new MissionObjectiveCardIdToImagePathConverter();

            object resolvedPath = converter.Convert(cardId, typeof(string), null, CultureInfo.InvariantCulture);

            Assert.That(resolvedPath, Is.EqualTo(expectedPath));
        }

        [TestCase(SpecialSpadeCardId)]
        [TestCase(SpecialDiamondCardId)]
        [TestCase(ZeroCardId)]
        public void ObjectiveCardConvert_SpecialOrInvalidCardId_ReturnsCardBackPath(int cardId)
        {
            MissionObjectiveCardIdToImagePathConverter converter = new MissionObjectiveCardIdToImagePathConverter();

            object resolvedPath = converter.Convert(cardId, typeof(string), null, CultureInfo.InvariantCulture);

            Assert.That(resolvedPath, Is.EqualTo(CardBackPath));
        }

        [Test]
        public void ObjectiveCardConvertBack_AnyValue_ReturnsDoNothing()
        {
            MissionObjectiveCardIdToImagePathConverter converter = new MissionObjectiveCardIdToImagePathConverter();

            object result = converter.ConvertBack(ObjectiveDiamondOnePath, typeof(int), null,
                CultureInfo.InvariantCulture);

            Assert.That(result, Is.EqualTo(Binding.DoNothing));
        }

        [TestCase(MissionObjectiveTokenKind.OrderOne, OrderOneTokenPath)]
        [TestCase(MissionObjectiveTokenKind.OrderTwo, OrderTwoTokenPath)]
        [TestCase(MissionObjectiveTokenKind.OrderThree, OrderThreeTokenPath)]
        [TestCase(MissionObjectiveTokenKind.OrderFour, OrderFourTokenPath)]
        [TestCase(MissionObjectiveTokenKind.OrderFive, OrderFiveTokenPath)]
        [TestCase(MissionObjectiveTokenKind.ArrowOne, ArrowOneTokenPath)]
        [TestCase(MissionObjectiveTokenKind.ArrowTwo, ArrowTwoTokenPath)]
        [TestCase(MissionObjectiveTokenKind.ArrowThree, ArrowThreeTokenPath)]
        [TestCase(MissionObjectiveTokenKind.ArrowFour, ArrowFourTokenPath)]
        [TestCase(MissionObjectiveTokenKind.Omega, OmegaTokenPath)]
        public void ObjectiveTokenConvert_KnownTokenKind_ReturnsExpectedIconPath(MissionObjectiveTokenKind tokenKind,
            string expectedPath)
        {
            MissionObjectiveTokenToImagePathConverter converter = new MissionObjectiveTokenToImagePathConverter();

            object resolvedPath = converter.Convert(tokenKind, typeof(string), null, CultureInfo.InvariantCulture);

            Assert.That(resolvedPath, Is.EqualTo(expectedPath));
        }

        [TestCase(MissionObjectiveTokenKind.None)]
        [TestCase((MissionObjectiveTokenKind)UndefinedTokenValue)]
        [TestCase(null)]
        [TestCase(NonNumericInput)]
        public void ObjectiveTokenConvert_NoneOrUnsupportedInput_ReturnsNull(object input)
        {
            MissionObjectiveTokenToImagePathConverter converter = new MissionObjectiveTokenToImagePathConverter();

            object resolvedPath = converter.Convert(input, typeof(string), null, CultureInfo.InvariantCulture);

            Assert.That(resolvedPath, Is.Null);
        }

        [Test]
        public void ObjectiveTokenConvertBack_AnyValue_ReturnsDoNothing()
        {
            MissionObjectiveTokenToImagePathConverter converter = new MissionObjectiveTokenToImagePathConverter();

            object result = converter.ConvertBack(OmegaTokenPath, typeof(MissionObjectiveTokenKind), null,
                CultureInfo.InvariantCulture);

            Assert.That(result, Is.EqualTo(Binding.DoNothing));
        }

        [TestCase(RadioTokenPosition.Highest, VerticalAlignment.Top)]
        [TestCase(RadioTokenPosition.Lowest, VerticalAlignment.Bottom)]
        [TestCase(RadioTokenPosition.Only, VerticalAlignment.Center)]
        [TestCase(RadioTokenPosition.Interference, VerticalAlignment.Center)]
        [TestCase(RadioTokenPosition.None, VerticalAlignment.Center)]
        public void RadioPositionConvert_TokenPosition_ReturnsExpectedVerticalAlignment(RadioTokenPosition position,
            VerticalAlignment expectedAlignment)
        {
            RadioTokenPositionToVerticalAlignmentConverter converter =
                new RadioTokenPositionToVerticalAlignmentConverter();

            object alignment = converter.Convert(position, typeof(VerticalAlignment), null,
                CultureInfo.InvariantCulture);

            Assert.That(alignment, Is.EqualTo(expectedAlignment));
        }

        [TestCase(null)]
        [TestCase(NonNumericInput)]
        public void RadioPositionConvert_NonEnumInput_ReturnsCenterAlignment(object input)
        {
            RadioTokenPositionToVerticalAlignmentConverter converter =
                new RadioTokenPositionToVerticalAlignmentConverter();

            object alignment = converter.Convert(input, typeof(VerticalAlignment), null, CultureInfo.InvariantCulture);

            Assert.That(alignment, Is.EqualTo(VerticalAlignment.Center));
        }

        [Test]
        public void RadioPositionConvertBack_AnyValue_ReturnsDoNothing()
        {
            RadioTokenPositionToVerticalAlignmentConverter converter =
                new RadioTokenPositionToVerticalAlignmentConverter();

            object result = converter.ConvertBack(VerticalAlignment.Top, typeof(RadioTokenPosition), null,
                CultureInfo.InvariantCulture);

            Assert.That(result, Is.EqualTo(Binding.DoNothing));
        }
    }
}
