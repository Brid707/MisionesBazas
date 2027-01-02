using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using View.Converters;
using ViewModel.Constants;

namespace View.Controls
{
    /// <summary>Draws a card face by stacking its symbols over the frame of the owner's card skin.</summary>
    public sealed class CardFaceView : FrameworkElement
    {
        private const double ArtworkWidth = 142;
        private const double ArtworkHeight = 190;
        private const double OriginalScale = 1;
        private const string ApplicationPackageAddress = "pack://application:,,,";

        public static readonly DependencyProperty CardIdProperty = DependencyProperty.Register(
            nameof(CardId), typeof(int?), typeof(CardFaceView),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty CardSkinProperty = DependencyProperty.Register(
            nameof(CardSkin), typeof(CardSkin), typeof(CardFaceView),
            new FrameworkPropertyMetadata(CardSkin.Default, FrameworkPropertyMetadataOptions.AffectsRender));

        public int? CardId
        {
            get => (int?)GetValue(CardIdProperty);
            set => SetValue(CardIdProperty, value);
        }

        public CardSkin CardSkin
        {
            get => (CardSkin)GetValue(CardSkinProperty);
            set => SetValue(CardSkinProperty, value);
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            return FitArtwork(availableSize);
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            return FitArtwork(finalSize);
        }

        protected override void OnRender(DrawingContext drawingContext)
        {
            var artworkArea = new Rect(RenderSize);
            foreach (string layerPath in CardArtworkPathResolver.ResolveCardLayerPaths(CardId, CardSkin))
            {
                var layerAddress = new Uri(ApplicationPackageAddress + layerPath, UriKind.Absolute);
                drawingContext.DrawImage(new BitmapImage(layerAddress), artworkArea);
            }
        }

        private static Size FitArtwork(Size availableSize)
        {
            double scale = Math.Min(availableSize.Width / ArtworkWidth, availableSize.Height / ArtworkHeight);
            double artworkScale = double.IsInfinity(scale) ? OriginalScale : scale;
            return new Size(ArtworkWidth * artworkScale, ArtworkHeight * artworkScale);
        }
    }
}
