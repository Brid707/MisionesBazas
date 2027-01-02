using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Media.Imaging;
using NUnit.Framework;
using TrickTakingMissions.Rules.Rules;
using View.Controls;
using View.Converters;
using ViewModel.Constants;

namespace Client.View.Tests
{
    [TestFixture]
    [Apartment(ApartmentState.STA)]
    [NonParallelizable]
    public sealed class TestsCardFaceView
    {
        private const int AceCardId = 1;
        private const int NumberCardId = 9;
        private const int SpecialCardId = 40;
        private const int UnknownCardId = 0;
        private const int ArtworkPixelWidth = 142;
        private const int ArtworkPixelHeight = 190;
        private const double SlotWidth = 71;
        private const double SlotHeight = 120;
        private const double FittedHeight = 95;
        private const string ApplicationPackageAddress = "pack://application:,,,";
        private const string SkinsFolder = "/View;component/Assets/Images/Cards/Skins/";

        private static readonly CardSkin[] CardSkins = (CardSkin[])Enum.GetValues(typeof(CardSkin));

        [OneTimeSetUp]
        public void PrepareApplication()
        {
            _ = Application.Current ?? new Application();
        }

        [TestCaseSource(nameof(CardSkins))]
        public void ResolveCardLayerPaths_EveryDeckCard_UsesPackagedArtworkOfSameSize(CardSkin cardSkin)
        {
            IEnumerable<string> artworkPaths = DeckRuleSet.CreateStandardDeck()
                .SelectMany(card => CardArtworkPathResolver.ResolveCardLayerPaths(card.IdCard, cardSkin))
                .Append(CardArtworkPathResolver.ResolveCardBackPath(cardSkin))
                .Distinct();

            string[] unexpectedPaths = artworkPaths.Where(path => !HasArtworkSize(path)).ToArray();

            Assert.That(unexpectedPaths, Is.Empty);
        }

        [TestCase(AceCardId, "Frames/Card_Frame_Ace_Gold.png", "Symbols/Card_Diamond_One.png")]
        [TestCase(NumberCardId, "Frames/Card_Frame_Number_Gold.png", "Symbols/Card_Diamond_Nine.png")]
        [TestCase(SpecialCardId, "Frames/Card_Frame_King_Gold.png", "Symbols/Card_Diamond_King.png")]
        public void ResolveCardLayerPaths_KnownCard_PlacesSymbolOverFrame(int cardId, string framePath,
            string symbolPath)
        {
            IReadOnlyList<string> layerPaths = CardArtworkPathResolver.ResolveCardLayerPaths(cardId, CardSkin.Gold);

            Assert.That(layerPaths, Is.EqualTo(new[] { SkinsFolder + framePath, SkinsFolder + symbolPath }));
        }

        [TestCase(null)]
        [TestCase(UnknownCardId)]
        public void ResolveCardLayerPaths_UnknownCard_ShowsCardBack(int? cardId)
        {
            IReadOnlyList<string> layerPaths = CardArtworkPathResolver.ResolveCardLayerPaths(cardId, CardSkin.Silver);

            Assert.That(layerPaths, Is.EqualTo(new[] { SkinsFolder + "Backs/Card_Back_Silver.png" }));
        }

        [Test]
        public void Measure_TallerSlot_KeepsArtworkProportion()
        {
            var cardFace = new CardFaceView { CardId = AceCardId };

            cardFace.Measure(new Size(SlotWidth, SlotHeight));

            Assert.That(cardFace.DesiredSize, Is.EqualTo(new Size(SlotWidth, FittedHeight)));
        }

        private static bool HasArtworkSize(string artworkPath)
        {
            var artwork = new BitmapImage(new Uri(ApplicationPackageAddress + artworkPath, UriKind.Absolute));
            return artwork.PixelWidth == ArtworkPixelWidth && artwork.PixelHeight == ArtworkPixelHeight;
        }
    }
}
