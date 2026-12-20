using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using Application.Models;
using Application.Ports;
using ProfileImages;

namespace Infrastructure.ProfileImages
{
    /// <summary>
    /// Validates image dimensions before decoding and produces PNG avatars without original EXIF metadata.
    /// </summary>
    public sealed class ProfileImageProcessor : IProfileImageProcessor
    {
        private const float CenteringDivisor = 2f;
        private const int OrientationPropertyId = 274;
        private const int DefaultExifOrientation = 1;

        public byte[] NormalizeProfileImage(byte[] selectedProfileImageBytes)
        {
            if (selectedProfileImageBytes == null || selectedProfileImageBytes.Length == 0 ||
                selectedProfileImageBytes.Length > ProfileImageLimitPolicy.MaximumUploadBytes)
            {
                throw new ProfileImageException(ProfileImageFailureCodeCatalog.ImageSizeExceeded);
            }
            ProfileImageHeader.ValidateDimensions(selectedProfileImageBytes);
            byte[] normalizedImage;
            try
            {
                using (var sourceStream = new MemoryStream(selectedProfileImageBytes, false))
                using (Image sourceImage = Image.FromStream(sourceStream, true, true))
                {
                    ApplyExifOrientation(sourceImage);
                    normalizedImage = EncodeNormalizedImage(sourceImage);
                }
            }
            catch (ArgumentException ex)
            {
                throw new ProfileImageException(ProfileImageFailureCodeCatalog.InvalidImageFormat, ex);
            }
            catch (ExternalException ex)
            {
                throw new ProfileImageException(ProfileImageFailureCodeCatalog.InvalidImageFormat, ex);
            }
            return normalizedImage;
        }

        private static byte[] EncodeNormalizedImage(Image sourceImage)
        {
            int outputSize = ProfileImageLimitPolicy.OutputPixelSize;
            byte[] normalizedImage;
            using (var targetImage = new Bitmap(outputSize, outputSize, PixelFormat.Format32bppArgb))
            using (Graphics graphics = Graphics.FromImage(targetImage))
            using (var targetStream = new MemoryStream())
            {
                graphics.Clear(Color.Transparent);
                graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                float imageScale = Math.Min((float)outputSize / sourceImage.Width,
                    (float)outputSize / sourceImage.Height);
                float imageWidth = sourceImage.Width * imageScale;
                float imageHeight = sourceImage.Height * imageScale;
                graphics.DrawImage(sourceImage, (outputSize - imageWidth) / CenteringDivisor,
                    (outputSize - imageHeight) / CenteringDivisor, imageWidth, imageHeight);
                targetImage.Save(targetStream, ImageFormat.Png);
                normalizedImage = targetStream.ToArray();
            }
            if (normalizedImage.Length > ProfileImageLimitPolicy.MaximumStoredImageBytes)
            {
                throw new ProfileImageException(ProfileImageFailureCodeCatalog.ImageSizeExceeded);
            }
            return normalizedImage;
        }

        private static void ApplyExifOrientation(Image sourceImage)
        {
            if (Array.IndexOf(sourceImage.PropertyIdList, OrientationPropertyId) >= 0)
            {
                byte[] orientationBytes = sourceImage.GetPropertyItem(OrientationPropertyId).Value;
                int orientation = orientationBytes.Length > 0 ? orientationBytes[0] : DefaultExifOrientation;
                RotateFlipType[] orientations =
                {
                    RotateFlipType.RotateNoneFlipNone, RotateFlipType.RotateNoneFlipNone,
                    RotateFlipType.RotateNoneFlipX, RotateFlipType.Rotate180FlipNone,
                    RotateFlipType.Rotate180FlipX, RotateFlipType.Rotate90FlipX,
                    RotateFlipType.Rotate90FlipNone, RotateFlipType.Rotate270FlipX,
                    RotateFlipType.Rotate270FlipNone
                };
                if (orientation > 0 && orientation < orientations.Length)
                {
                    sourceImage.RotateFlip(orientations[orientation]);
                }
            }
        }
    }
}
