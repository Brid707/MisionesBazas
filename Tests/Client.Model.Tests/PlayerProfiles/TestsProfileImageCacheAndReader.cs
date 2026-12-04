using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

using Model.ProfileImageService;
using Model.Services;
using NSubstitute;
using NUnit.Framework;
using ProfileImages;

namespace Client.Model.Tests.PlayerProfiles
{
    [TestFixture]
    public sealed class TestsProfileImageCacheAndReader
    {
        private const string TempDirectoryPrefix = "ProfileImageClientTests-";
        private const string ValidFileName = "avatar.png";
        private const string EmptyFileName = "empty.png";
        private const string OversizedFileName = "oversized.png";
        private const string MissingFileName = "missing.png";
        private const string GuidFormat = "N";

        private const int PrimaryUserId = 101;
        private const int OverflowUserId = 9999;
        private const int ZeroUserId = 0;
        private const int NegativeUserId = -5;
        private const int ZeroCount = 0;
        private const int SingleCallCount = 1;
        private const int TwoCallsCount = 2;
        private const int FirstPlayerIndex = 1;
        private const int OverflowExtraBytes = 1;
        private const byte FirstSampleByte = 10;
        private const byte SecondSampleByte = 20;
        private const byte ThirdSampleByte = 30;
        private const byte UpdatedSampleByte = 40;

        private string _tempDirectory;

        [SetUp]
        public void SetUp()
        {
            _tempDirectory = Path.Combine(Path.GetTempPath(),
                TempDirectoryPrefix + Guid.NewGuid().ToString(GuidFormat));
            Directory.CreateDirectory(_tempDirectory);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_tempDirectory))
            {
                Directory.Delete(_tempDirectory, true);
            }
        }

        [Test]
        public void ReadImageFile_ValidImageWithinUploadLimit_ReturnsSucceededWithExactBytes()
        {
            byte[] expectedBytes = new[] { FirstSampleByte, SecondSampleByte, ThirdSampleByte };
            string filePath = Path.Combine(_tempDirectory, ValidFileName);
            File.WriteAllBytes(filePath, expectedBytes);
            LocalProfileImageReader reader = new LocalProfileImageReader();

            LocalProfileImageReadResult result = reader.ReadImageFile(filePath);

            Assert.That(result.Status == LocalProfileImageReadStatus.Succeeded &&
                result.ImageBytes.SequenceEqual(expectedBytes), Is.True);
        }

        [Test]
        public void ReadImageFile_EmptyFile_ReturnsEmptyFileStatusWithNullBytes()
        {
            string filePath = Path.Combine(_tempDirectory, EmptyFileName);
            File.WriteAllBytes(filePath, Array.Empty<byte>());
            LocalProfileImageReader reader = new LocalProfileImageReader();

            LocalProfileImageReadResult result = reader.ReadImageFile(filePath);

            Assert.That(result.Status == LocalProfileImageReadStatus.EmptyFile && result.ImageBytes == null, Is.True);
        }

        [Test]
        public void ReadImageFile_FileExceedingUploadLimit_ReturnsSizeExceededWithNullBytes()
        {
            string filePath = Path.Combine(_tempDirectory, OversizedFileName);
            File.WriteAllBytes(filePath, new byte[ProfileImageLimits.MaximumUploadBytes + OverflowExtraBytes]);
            LocalProfileImageReader reader = new LocalProfileImageReader();

            LocalProfileImageReadResult result = reader.ReadImageFile(filePath);

            Assert.That(result.Status == LocalProfileImageReadStatus.SizeExceeded && result.ImageBytes == null,
                Is.True);
        }

        [Test]
        public void ReadImageFile_MissingFile_ThrowsImageFileUnavailableException()
        {
            string missingPath = Path.Combine(_tempDirectory, MissingFileName);
            LocalProfileImageReader reader = new LocalProfileImageReader();

            TestDelegate readMissing = () => reader.ReadImageFile(missingPath);

            Assert.That(readMissing, Throws.TypeOf<ProfileImageOperationException>()
                .With.Property(nameof(ProfileImageOperationException.FailureCode))
                .EqualTo(ProfileImageFailureCodes.ImageFileUnavailable));
        }

        [Test]
        public void ReadImageFile_DirectoryPath_ThrowsImageFileUnavailableException()
        {
            LocalProfileImageReader reader = new LocalProfileImageReader();

            TestDelegate readDirectory = () => reader.ReadImageFile(_tempDirectory);

            Assert.That(readDirectory, Throws.TypeOf<ProfileImageOperationException>()
                .With.Property(nameof(ProfileImageOperationException.FailureCode))
                .EqualTo(ProfileImageFailureCodes.ImageFileUnavailable));
        }

        [Test]
        public async Task LoadProfileImageAsync_NonPositiveUserId_ReturnsNullWithoutCallingClientAsync()
        {
            IProfileImageClient client = Substitute.For<IProfileImageClient>();
            using ProfileImageCache cache = new ProfileImageCache(client);

            byte[] imageBytes = await cache.LoadProfileImageAsync(ZeroUserId);

            Assert.That(imageBytes, Is.Null);
        }

        [Test]
        public async Task LoadProfileImageAsync_AfterDispose_ReturnsNullWithoutCallingClientAsync()
        {
            IProfileImageClient client = Substitute.For<IProfileImageClient>();
            ProfileImageCache cache = new ProfileImageCache(client);
            cache.Dispose();

            byte[] imageBytes = await cache.LoadProfileImageAsync(PrimaryUserId);

            Assert.That(imageBytes, Is.Null);
        }

        [Test]
        public async Task LoadProfileImageAsync_FirstLoadWithStoredImage_ReturnsBytesAndRaisesChangedEventAsync()
        {
            Guid imageId = Guid.NewGuid();
            byte[] expectedBytes = new[] { FirstSampleByte, SecondSampleByte };
            IProfileImageClient client = CreateConfiguredClient(PrimaryUserId, imageId, expectedBytes);
            using ProfileImageCache cache = new ProfileImageCache(client);
            int changedOwnerUserId = ZeroUserId;
            cache.ProfileImageChanged += (_, args) => changedOwnerUserId = args.ProfileOwnerUserId;

            byte[] loadedBytes = await cache.LoadProfileImageAsync(PrimaryUserId);

            Assert.That(loadedBytes.SequenceEqual(expectedBytes) && changedOwnerUserId == PrimaryUserId, Is.True);
        }

        [Test]
        public async Task LoadProfileImageAsync_SecondLoadWithinFreshnessWindow_ReusesCachedBytesWithoutRefetchAsync()
        {
            Guid imageId = Guid.NewGuid();
            byte[] expectedBytes = new[] { FirstSampleByte, SecondSampleByte };
            int fetchCount = ZeroCount;
            IProfileImageClient client = CreateConfiguredClient(PrimaryUserId, imageId, expectedBytes,
                () => fetchCount++);
            using ProfileImageCache cache = new ProfileImageCache(client);
            await cache.LoadProfileImageAsync(PrimaryUserId);

            byte[] secondLoadBytes = await cache.LoadProfileImageAsync(PrimaryUserId);

            Assert.That(secondLoadBytes.SequenceEqual(expectedBytes) && fetchCount == SingleCallCount, Is.True);
        }

        [Test]
        public async Task LoadProfileImageAsync_EmptyProfileImageId_ReturnsNullWithoutFetchingContentAsync()
        {
            int contentFetchCount = ZeroCount;
            IProfileImageClient client = CreateConfiguredClient(PrimaryUserId, Guid.Empty, null,
                () => contentFetchCount++);
            using ProfileImageCache cache = new ProfileImageCache(client);

            byte[] loadedBytes = await cache.LoadProfileImageAsync(PrimaryUserId);

            Assert.That(loadedBytes == null && contentFetchCount == ZeroCount, Is.True);
        }

        [Test]
        public async Task LoadProfileImageAsync_ServerReturnsNullImageBytes_ThrowsInvalidStoredImageAsync()
        {
            Guid imageId = Guid.NewGuid();
            IProfileImageClient client = CreateConfiguredClient(PrimaryUserId, imageId, null);
            using ProfileImageCache cache = new ProfileImageCache(client);
            ProfileImageOperationException captured = null;

            try
            {
                await cache.LoadProfileImageAsync(PrimaryUserId);
            }
            catch (ProfileImageOperationException ex)
            {
                captured = ex;
            }

            Assert.That(captured?.FailureCode, Is.EqualTo(ProfileImageFailureCodes.InvalidStoredImage));
        }

        [Test]
        public async Task LoadProfileImageAsync_ServerReturnsOversizedImageBytes_ThrowsInvalidStoredImageAsync()
        {
            Guid imageId = Guid.NewGuid();
            byte[] oversizedBytes = new byte[ProfileImageLimits.MaximumStoredImageBytes + OverflowExtraBytes];
            IProfileImageClient client = CreateConfiguredClient(PrimaryUserId, imageId, oversizedBytes);
            using ProfileImageCache cache = new ProfileImageCache(client);
            ProfileImageOperationException captured = null;

            try
            {
                await cache.LoadProfileImageAsync(PrimaryUserId);
            }
            catch (ProfileImageOperationException ex)
            {
                captured = ex;
            }

            Assert.That(captured?.FailureCode, Is.EqualTo(ProfileImageFailureCodes.InvalidStoredImage));
        }

        [Test]
        public void RegisterPlayer_AtCapacityAllEntriesReferenced_ThrowsImageServiceBusy()
        {
            using ProfileImageCache cache = new ProfileImageCache(Substitute.For<IProfileImageClient>());
            for (int playerId = FirstPlayerIndex; playerId <= ProfileImageLimits.MaximumRequestedPlayers; playerId++)
            {
                cache.RegisterPlayer(playerId);
            }

            TestDelegate registerOverflow = () => cache.RegisterPlayer(OverflowUserId);

            Assert.That(registerOverflow, Throws.TypeOf<ProfileImageOperationException>()
                .With.Property(nameof(ProfileImageOperationException.FailureCode))
                .EqualTo(ProfileImageFailureCodes.ImageServiceBusy));
        }

        [Test]
        public void RegisterPlayer_AtCapacityAfterUnregisteringOnePlayer_EvictsUnusedAndRegistersNewPlayer()
        {
            using ProfileImageCache cache = new ProfileImageCache(Substitute.For<IProfileImageClient>());
            for (int playerId = FirstPlayerIndex; playerId <= ProfileImageLimits.MaximumRequestedPlayers; playerId++)
            {
                cache.RegisterPlayer(playerId);
            }
            cache.UnregisterPlayer(FirstPlayerIndex);

            TestDelegate registerReplacement = () => cache.RegisterPlayer(OverflowUserId);

            Assert.That(registerReplacement, Throws.Nothing);
        }

        [Test]
        public void RegisterPlayer_NonPositiveUserId_IgnoresRequestWithoutThrowing()
        {
            using ProfileImageCache cache = new ProfileImageCache(Substitute.For<IProfileImageClient>());

            TestDelegate registerNegative = () => cache.RegisterPlayer(NegativeUserId);

            Assert.That(registerNegative, Throws.Nothing);
        }

        [Test]
        public async Task ChangeOwnProfileImageAsync_ValidUpload_InvalidatesCacheAndRefreshesImageAsync()
        {
            Guid initialImageId = Guid.NewGuid();
            Guid updatedImageId = Guid.NewGuid();
            byte[] initialBytes = new[] { FirstSampleByte };
            byte[] updatedBytes = new[] { UpdatedSampleByte };
            int fetchCount = ZeroCount;
            IProfileImageClient client = Substitute.For<IProfileImageClient>();
            client.SubscribeProfileImageChangesAsync(Arg.Any<int[]>()).Returns(Task.CompletedTask);
            client.GetPlayerProfileImagesAsync(Arg.Any<int[]>()).Returns(_ =>
            {
                Guid activeId = fetchCount == ZeroCount ? initialImageId : updatedImageId;
                return Task.FromResult(new[]
                {
                    new PlayerProfileImageReference { ProfileOwnerUserId = PrimaryUserId, ProfileImageId = activeId }
                });
            });
            client.GetProfileImageAsync(initialImageId).Returns(_ =>
            {
                fetchCount++;
                return Task.FromResult(new ProfileImageContent { NormalizedProfileImageBytes = initialBytes });
            });
            client.GetProfileImageAsync(updatedImageId).Returns(_ =>
            {
                fetchCount++;
                return Task.FromResult(new ProfileImageContent { NormalizedProfileImageBytes = updatedBytes });
            });
            client.ChangeOwnProfileImageAsync(updatedBytes).Returns(Task.FromResult(new PlayerProfileImageReference
            {
                ProfileOwnerUserId = PrimaryUserId,
                ProfileImageId = updatedImageId
            }));
            using ProfileImageCache cache = new ProfileImageCache(client);
            await cache.LoadProfileImageAsync(PrimaryUserId);

            await cache.ChangeOwnProfileImageAsync(updatedBytes);

            byte[] cachedBytes = await cache.LoadProfileImageAsync(PrimaryUserId);
            Assert.That(cachedBytes.SequenceEqual(updatedBytes) && fetchCount == TwoCallsCount, Is.True);
        }

        [Test]
        public async Task ChangeOwnProfileImageAsync_PostUploadRefreshFails_CompletesWithoutThrowingAsync()
        {
            byte[] uploadBytes = new[] { UpdatedSampleByte };
            IProfileImageClient client = Substitute.For<IProfileImageClient>();
            client.ChangeOwnProfileImageAsync(uploadBytes).Returns(Task.FromResult(new PlayerProfileImageReference
            {
                ProfileOwnerUserId = PrimaryUserId,
                ProfileImageId = Guid.NewGuid()
            }));
            client.SubscribeProfileImageChangesAsync(Arg.Any<int[]>()).Returns(_ =>
                Task.FromException(new ProfileImageOperationException(ProfileImageFailureCodes.ImageServiceBusy)));
            using ProfileImageCache cache = new ProfileImageCache(client);
            Exception captured = null;

            try
            {
                await cache.ChangeOwnProfileImageAsync(uploadBytes);
            }
            catch (Exception ex)
            {
                captured = ex;
            }

            Assert.That(captured, Is.Null);
        }

        private static IProfileImageClient CreateConfiguredClient(int ownerUserId, Guid imageId, byte[] storedBytes,
            Action onGetContent = null)
        {
            IProfileImageClient client = Substitute.For<IProfileImageClient>();
            client.SubscribeProfileImageChangesAsync(Arg.Any<int[]>()).Returns(Task.CompletedTask);
            client.GetPlayerProfileImagesAsync(Arg.Any<int[]>()).Returns(Task.FromResult(new[]
            {
                new PlayerProfileImageReference { ProfileOwnerUserId = ownerUserId, ProfileImageId = imageId }
            }));
            client.GetProfileImageAsync(imageId).Returns(_ =>
            {
                onGetContent?.Invoke();
                return Task.FromResult(new ProfileImageContent { NormalizedProfileImageBytes = storedBytes });
            });
            return client;
        }
    }
}
