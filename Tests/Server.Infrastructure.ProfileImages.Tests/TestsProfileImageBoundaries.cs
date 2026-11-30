using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using Application.Models;
using Infrastructure.ProfileImages;
using NUnit.Framework;
using ProfileImages;
using TrickTakingMissions.Logging.Abstractions;

namespace Server.Infrastructure.ProfileImages.Tests
{
    [TestFixture]
    public sealed class TestsProfileImageBoundaries
    {
        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2097153)]
        public void NormalizeImage_EmptyCorruptOrOversizedInput_ProducesControlledFailure(int inputSize)
        {
            var processor = new ProfileImageProcessor();
            Assert.Throws<ProfileImageException>(() => processor.NormalizeProfileImage(new byte[inputSize]));
        }

        [Test]
        public void NormalizeImage_NullInput_ProducesControlledFailure()
        {
            var processor = new ProfileImageProcessor();
            Assert.Throws<ProfileImageException>(() => processor.NormalizeProfileImage(null));
        }

        [TestCase(80, 40)]
        [TestCase(40, 80)]
        public void NormalizeImage_LandscapeOrPortrait_ProducesBoundedSquarePng(int width, int height)
        {
            byte[] selectedImage;
            using (var sourceImage = new Bitmap(width, height))
            using (var sourceStream = new MemoryStream())
            {
                sourceImage.Save(sourceStream, ImageFormat.Png);
                selectedImage = sourceStream.ToArray();
            }
            byte[] normalizedBytes = new ProfileImageProcessor().NormalizeProfileImage(selectedImage);
            using (var normalizedStream = new MemoryStream(normalizedBytes))
            using (Image normalizedImage = Image.FromStream(normalizedStream))
            {
                Assert.That(normalizedImage.Width, Is.EqualTo(ProfileImageLimits.OutputPixelSize));
                Assert.That(normalizedImage.Height, Is.EqualTo(ProfileImageLimits.OutputPixelSize));
                Assert.That(normalizedImage.RawFormat.Guid, Is.EqualTo(ImageFormat.Png.Guid));
                Assert.That(normalizedBytes.Length, Is.LessThanOrEqualTo(ProfileImageLimits.MaximumStoredImageBytes));
            }
        }

        [Test]
        public void ImageStorage_MissingImage_ProducesControlledFailure()
        {
            string isolatedDirectory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            var storage = new FileProfileImageStorage(isolatedDirectory, NullLoggerService.Instance);
            Assert.Throws<ProfileImageException>(() => storage.ReadProfileImage(Guid.NewGuid()));
            Assert.That(Directory.Exists(isolatedDirectory), Is.False);
        }

        [Test]
        public void ImageStorage_SaveReadDelete_DoesNotLeavePendingFiles()
        {
            string isolatedDirectory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            var storage = new FileProfileImageStorage(isolatedDirectory, NullLoggerService.Instance);
            Guid imageId = Guid.NewGuid();
            byte[] normalizedBytes = { 1, 2, 3 };
            string createdFilePath = null;
            try
            {
                storage.SaveProfileImage(imageId, normalizedBytes);
                string[] savedFiles = Directory.GetFiles(isolatedDirectory);
                Assert.That(savedFiles.Length, Is.EqualTo(1));
                createdFilePath = savedFiles[0];
                Assert.That(Path.GetExtension(createdFilePath), Is.EqualTo(".png"));
                Assert.That(storage.ReadProfileImage(imageId), Is.EqualTo(normalizedBytes));
                storage.DeleteProfileImage(imageId);
                Assert.That(Directory.GetFiles(isolatedDirectory), Is.Empty);
            }
            finally
            {
                if (createdFilePath != null && File.Exists(createdFilePath))
                {
                    File.Delete(createdFilePath);
                }
                if (Directory.Exists(isolatedDirectory) && Directory.GetFiles(isolatedDirectory).Length == 0)
                {
                    Directory.Delete(isolatedDirectory);
                }
            }
        }
    }
}
