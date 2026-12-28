using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using Application.Models;
using Infrastructure.ProfileImages;
using NUnit.Framework;
using ProfileImages;

namespace Server.Infrastructure.ProfileImages.Tests
{
    [TestFixture]
    public sealed class TestsProfileImageProcessor
    {
        private const int EmptyInputSize = 0;
        private const int TooSmallInputSize = 1;
        private const int OversizedInputBytes = 2097153;
        private const int LongImageSide = 80;
        private const int ShortImageSide = 40;

        [TestCase(EmptyInputSize)]
        [TestCase(TooSmallInputSize)]
        [TestCase(OversizedInputBytes)]
        public void NormalizeProfileImage_InvalidInput_ReturnsControlledFailure(int inputSize)
        {
            var processor = new ProfileImageProcessor();
            byte[] selectedImage = new byte[inputSize];

            TestDelegate normalizeImage = () => processor.NormalizeProfileImage(selectedImage);

            Assert.That(normalizeImage, Throws.TypeOf<ProfileImageException>());
        }

        [Test]
        public void NormalizeProfileImage_NullInput_ReturnsControlledFailure()
        {
            var processor = new ProfileImageProcessor();

            TestDelegate normalizeImage = () => processor.NormalizeProfileImage(null);

            Assert.That(normalizeImage, Throws.TypeOf<ProfileImageException>());
        }

        [TestCase(LongImageSide, ShortImageSide)]
        [TestCase(ShortImageSide, LongImageSide)]
        public void NormalizeProfileImage_ValidOrientation_ProducesOutputWidth(int width, int height)
        {
            byte[] selectedImage = CreatePng(width, height);

            byte[] normalizedBytes = new ProfileImageProcessor().NormalizeProfileImage(selectedImage);

            Assert.That(ReadImageSize(normalizedBytes).Width, Is.EqualTo(ProfileImageLimitPolicy.OutputPixelSize));
        }

        [TestCase(LongImageSide, ShortImageSide)]
        [TestCase(ShortImageSide, LongImageSide)]
        public void NormalizeProfileImage_ValidOrientation_ProducesOutputHeight(int width, int height)
        {
            byte[] selectedImage = CreatePng(width, height);

            byte[] normalizedBytes = new ProfileImageProcessor().NormalizeProfileImage(selectedImage);

            Assert.That(ReadImageSize(normalizedBytes).Height, Is.EqualTo(ProfileImageLimitPolicy.OutputPixelSize));
        }

        [TestCase(LongImageSide, ShortImageSide)]
        [TestCase(ShortImageSide, LongImageSide)]
        public void NormalizeProfileImage_ValidOrientation_ProducesPngFormat(int width, int height)
        {
            byte[] selectedImage = CreatePng(width, height);

            byte[] normalizedBytes = new ProfileImageProcessor().NormalizeProfileImage(selectedImage);

            Assert.That(ReadImageFormat(normalizedBytes), Is.EqualTo(ImageFormat.Png.Guid));
        }

        [TestCase(LongImageSide, ShortImageSide)]
        [TestCase(ShortImageSide, LongImageSide)]
        public void NormalizeProfileImage_ValidOrientation_RespectsStoredSizeLimit(int width, int height)
        {
            byte[] selectedImage = CreatePng(width, height);

            byte[] normalizedBytes = new ProfileImageProcessor().NormalizeProfileImage(selectedImage);

            Assert.That(normalizedBytes.Length, Is.LessThanOrEqualTo(ProfileImageLimitPolicy.MaximumStoredImageBytes));
        }

        private static Size ReadImageSize(byte[] imageBytes)
        {
            using (var imageStream = new MemoryStream(imageBytes))
            using (Image image = Image.FromStream(imageStream))
            {
                return image.Size;
            }
        }

        private static Guid ReadImageFormat(byte[] imageBytes)
        {
            using (var imageStream = new MemoryStream(imageBytes))
            using (Image image = Image.FromStream(imageStream))
            {
                return image.RawFormat.Guid;
            }
        }

        private static byte[] CreatePng(int width, int height)
        {
            byte[] selectedImage;
            using (var sourceImage = new Bitmap(width, height))
            using (var sourceStream = new MemoryStream())
            {
                sourceImage.Save(sourceStream, ImageFormat.Png);
                selectedImage = sourceStream.ToArray();
            }

            return selectedImage;
        }
    }
}
