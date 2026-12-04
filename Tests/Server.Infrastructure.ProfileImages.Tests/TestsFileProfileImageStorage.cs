using System;
using System.IO;
using System.Linq;
using Application.Models;
using Infrastructure.ProfileImages;
using NUnit.Framework;
using TestSupport;
using TrickTakingMissions.Logging.Abstractions;

namespace Server.Infrastructure.ProfileImages.Tests
{
    [TestFixture]
    public sealed class TestsFileProfileImageStorage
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
            byte[] imageBytes = { 1, 2, 3 };
            _storage.SaveProfileImage(imageId, imageBytes);

            string[] savedFiles = Directory.GetFiles(_isolatedDirectory);

            Assert.That(savedFiles.Length, Is.EqualTo(1));
        }

        [Test]
        public void SaveProfileImage_NewImage_UsesPngExtension()
        {
            Guid imageId = Guid.NewGuid();
            byte[] imageBytes = { 1, 2, 3 };
            _storage.SaveProfileImage(imageId, imageBytes);

            string[] savedFiles = Directory.GetFiles(_isolatedDirectory);

            Assert.That(Path.GetExtension(savedFiles.Single()), Is.EqualTo(".png"));
        }

        [Test]
        public void ReadProfileImage_SavedImage_ReturnsStoredBytes()
        {
            Guid imageId = Guid.NewGuid();
            byte[] imageBytes = { 1, 2, 3 };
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
    }
}
