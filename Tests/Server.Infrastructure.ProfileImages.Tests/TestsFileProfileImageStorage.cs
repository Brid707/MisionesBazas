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
        private const string TempDirectoryPrefix = "MisionesBazas-ImageTest-";
        private const string GuidFormat = "N";
        private const string ExpectedPngExtension = ".png";
        private const int ExpectedSavedFileCount = 1;

        private static readonly byte[] SampleImageBytes = { 1, 2, 3 };

        private string _isolatedDirectory;
        private FileProfileImageStorage _storage;

        [SetUp]
        public void SetUp()
        {
            _isolatedDirectory = Path.Combine(Path.GetTempPath(),
                TempDirectoryPrefix + Guid.NewGuid().ToString(GuidFormat));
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
            _storage.SaveProfileImage(imageId, SampleImageBytes);

            string[] savedFiles = Directory.GetFiles(_isolatedDirectory);

            Assert.That(savedFiles.Length, Is.EqualTo(ExpectedSavedFileCount));
        }

        [Test]
        public void SaveProfileImage_NewImage_UsesPngExtension()
        {
            Guid imageId = Guid.NewGuid();
            _storage.SaveProfileImage(imageId, SampleImageBytes);

            string[] savedFiles = Directory.GetFiles(_isolatedDirectory);

            Assert.That(Path.GetExtension(savedFiles.Single()), Is.EqualTo(ExpectedPngExtension));
        }

        [Test]
        public void ReadProfileImage_SavedImage_ReturnsStoredBytes()
        {
            Guid imageId = Guid.NewGuid();
            _storage.SaveProfileImage(imageId, SampleImageBytes);

            byte[] storedBytes = _storage.ReadProfileImage(imageId);

            Assert.That(storedBytes, Is.EqualTo(SampleImageBytes));
        }

        [Test]
        public void DeleteProfileImage_SavedImage_RemovesStoredFile()
        {
            Guid imageId = Guid.NewGuid();
            _storage.SaveProfileImage(imageId, SampleImageBytes);

            _storage.DeleteProfileImage(imageId);

            Assert.That(Directory.GetFiles(_isolatedDirectory), Is.Empty);
        }
    }
}
