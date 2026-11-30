using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;

using Application.Models;
using Infrastructure.ProfileImages;
using NUnit.Framework;
using ProfileImages;
using TestSupport;
using TrickTakingMissions.Logging.Abstractions;

namespace Server.Infrastructure.ProfileImages.Tests
{
    [TestFixture]
    public sealed class TestsProfileImageBoundaries
    {
        private string _isolatedDirectory;
        private FileProfileImageStorage _storage;
        [SetUp]
        public void SetUp()
        {
            _isolatedDirectory = Path.Combine(Path.GetTempPath(),
                "MisionesBazas-ImageTest-" + Guid.NewGuid().ToString("N"));
            _storage = new FileProfileImageStorage(_isolatedDirectory, NullLoggerService.Instance);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_isolatedDirectory))
            {
                foreach (string createdFile in Directory.GetFiles(_isolatedDirectory))
                {
                    File.Delete(createdFile);
                }

                Directory.Delete(_isolatedDirectory);
            }
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2097153)]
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

        [TestCase(80, 40)]
        [TestCase(40, 80)]
        public void NormalizeProfileImage_ValidOrientation_UsesConfiguredWidth(int width, int height)
        {
            byte[] selectedImage = CreatePng(width, height);

            byte[] normalizedBytes = new ProfileImageProcessor().NormalizeProfileImage(selectedImage);
            using (var normalizedStream = new MemoryStream(normalizedBytes))
            using (Image normalizedImage = Image.FromStream(normalizedStream))
            {

                Assert.That(normalizedImage.Width, Is.EqualTo(ProfileImageLimits.OutputPixelSize));
            }
        }

        [TestCase(80, 40)]
        [TestCase(40, 80)]
        public void NormalizeProfileImage_ValidOrientation_UsesConfiguredHeight(int width, int height)
        {
            byte[] selectedImage = CreatePng(width, height);

            byte[] normalizedBytes = new ProfileImageProcessor().NormalizeProfileImage(selectedImage);
            using (var normalizedStream = new MemoryStream(normalizedBytes))
            using (Image normalizedImage = Image.FromStream(normalizedStream))
            {

                Assert.That(normalizedImage.Height, Is.EqualTo(ProfileImageLimits.OutputPixelSize));
            }
        }

        [TestCase(80, 40)]
        [TestCase(40, 80)]
        public void NormalizeProfileImage_ValidOrientation_ProducesPng(int width, int height)
        {
            byte[] selectedImage = CreatePng(width, height);

            byte[] normalizedBytes = new ProfileImageProcessor().NormalizeProfileImage(selectedImage);
            using (var normalizedStream = new MemoryStream(normalizedBytes))
            using (Image normalizedImage = Image.FromStream(normalizedStream))
            {

                Assert.That(normalizedImage.RawFormat.Guid, Is.EqualTo(ImageFormat.Png.Guid));
            }
        }

        [TestCase(80, 40)]
        [TestCase(40, 80)]
        public void NormalizeProfileImage_ValidOrientation_RespectsStoredByteLimit(int width, int height)
        {
            byte[] selectedImage = CreatePng(width, height);

            byte[] normalizedBytes = new ProfileImageProcessor().NormalizeProfileImage(selectedImage);
            using (var normalizedStream = new MemoryStream(normalizedBytes))
            using (Image normalizedImage = Image.FromStream(normalizedStream))
            {

                Assert.That(normalizedBytes.Length, Is.LessThanOrEqualTo(ProfileImageLimits.MaximumStoredImageBytes));
            }
        }

        [Test]
        public void ReadProfileImage_MissingImage_ReturnsControlledFailure()
        {
            Guid missingImageId = Guid.NewGuid();

            TestDelegate readImage = () => _storage.ReadProfileImage(missingImageId);

            Assert.That(readImage, Throws.TypeOf<ProfileImageException>());
        }

        [Test]
        public void ReadProfileImage_MissingImage_DoesNotCreateDirectory()
        {
            Guid missingImageId = Guid.NewGuid();

            ExceptionCapture.Capture<ProfileImageException>(() => _storage.ReadProfileImage(missingImageId));

            Assert.That(Directory.Exists(_isolatedDirectory), Is.False);
        }

        [Test]
        public void SaveProfileImage_NewImage_CreatesOnlyFinalFile()
        {
            Guid imageId = Guid.NewGuid();
            byte[] imageBytes =
            {
                1,
                2,
                3
            };
            _storage.SaveProfileImage(imageId, imageBytes);

            string[] savedFiles = Directory.GetFiles(_isolatedDirectory);

            Assert.That(savedFiles.Length, Is.EqualTo(1));
        }

        [Test]
        public void SaveProfileImage_NewImage_UsesPngExtension()
        {
            Guid imageId = Guid.NewGuid();
            byte[] imageBytes =
            {
                1,
                2,
                3
            };
            _storage.SaveProfileImage(imageId, imageBytes);

            string[] savedFiles = Directory.GetFiles(_isolatedDirectory);

            Assert.That(Path.GetExtension(savedFiles.Single()), Is.EqualTo(".png"));
        }

        [Test]
        public void ReadProfileImage_SavedImage_ReturnsStoredBytes()
        {
            Guid imageId = Guid.NewGuid();
            byte[] imageBytes =
            {
                1,
                2,
                3
            };
            _storage.SaveProfileImage(imageId, imageBytes);

            byte[] storedBytes = _storage.ReadProfileImage(imageId);

            Assert.That(storedBytes, Is.EqualTo(imageBytes));
        }

        [Test]
        public void DeleteProfileImage_SavedImage_RemovesStoredFile()
        {
            Guid imageId = Guid.NewGuid();
            _storage.SaveProfileImage(imageId, new byte[] { 1, 2, 3 });

            _storage.DeleteProfileImage(imageId);

            Assert.That(Directory.GetFiles(_isolatedDirectory), Is.Empty);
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
