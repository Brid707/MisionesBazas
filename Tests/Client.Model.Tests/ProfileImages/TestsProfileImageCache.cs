using System;
using System.Linq;
using System.Threading.Tasks;
using Model.ProfileImageService;
using Model.Services;
using Model.Session;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Client.Model.Tests.ProfileImages
{
    [TestFixture]
    [NonParallelizable]
    public sealed class TestsProfileImageCache
    {
        private const int OwnerUserId = 7;
        private static readonly byte[] DownloadedImage = { 5, 6, 9 };
        private static readonly Guid DownloadedImageId = new Guid("8f6d2c51-3b7e-4a90-9c14-5e2d7a1b6f38");

        [Test]
        public async Task ChangeOwnProfileImageAsync_DisplayRefreshFails_LogsWarningAsync()
        {
            ILoggerService logger = Substitute.For<ILoggerService>();
            using (IProfileImageClient client = Substitute.For<IProfileImageClient>())
            {
                client.ChangeOwnProfileImageAsync(Arg.Any<byte[]>()).Returns(Task.FromResult(
                    new PlayerProfileImageReference { ProfileOwnerUserId = OwnerUserId }));
                client.SubscribeProfileImageChangesAsync(Arg.Any<int[]>())
                    .Returns(Task.FromException(new ProfileImageOperationException()));
                using (var cache = new ProfileImageCache(client, logger))
                {
                    await cache.ChangeOwnProfileImageAsync(new byte[1]);
                }
            }

            Assert.That(logger.ReceivedCalls().Count(call =>
                call.GetMethodInfo().Name == nameof(ILoggerService.Warning)), Is.EqualTo(1));
        }

        [Test]
        public async Task LoadProfileImageAsync_RevalidationFails_ReturnsDownloadedImageAsync()
        {
            byte[] imageBytes;
            using (IProfileImageClient client = CreateClientWithImage())
            using (var cache = new ProfileImageCache(client, Substitute.For<ILoggerService>()))
            {
                await cache.LoadProfileImageAsync(OwnerUserId);
                ConfigureReferenceFailure(client);
                client.ProfileImageChanged += Raise.EventWith(client, new ProfileImageChangedEventArgs(OwnerUserId));

                imageBytes = await cache.LoadProfileImageAsync(OwnerUserId);
            }

            Assert.That(imageBytes, Is.EqualTo(DownloadedImage));
        }

        [Test]
        public async Task LoadProfileImageAsync_FirstValidationFails_ReturnsNoImageAsync()
        {
            byte[] imageBytes;
            using (IProfileImageClient client = CreateClientWithImage())
            using (var cache = new ProfileImageCache(client, Substitute.For<ILoggerService>()))
            {
                ConfigureReferenceFailure(client);

                imageBytes = await cache.LoadProfileImageAsync(OwnerUserId);
            }

            Assert.That(imageBytes, Is.Null);
        }

        [Test]
        public async Task ChangeOwnProfileImageAsync_SessionChangesWhileQueued_RejectsQueuedUploadAsync()
        {
            UserSession.Current.SetUser(new UserSessionData
            {
                IdUser = OwnerUserId,
                AccountSessionToken = "first"
            });
            var completion = new TaskCompletionSource<PlayerProfileImageReference>();
            using (IProfileImageClient client = CreateClientWithImage())
            using (var cache = new ProfileImageCache(client, Substitute.For<ILoggerService>()))
            {
                client.ChangeOwnProfileImageAsync(Arg.Any<byte[]>()).Returns(completion.Task);
                try
                {
                    Task firstUpload = cache.ChangeOwnProfileImageAsync(DownloadedImage);
                    Task queuedUpload = cache.ChangeOwnProfileImageAsync(DownloadedImage);

                    UserSession.Current.SetUser(new UserSessionData
                    {
                        IdUser = OwnerUserId + 1,
                        AccountSessionToken = "second"
                    });
                    completion.SetResult(new PlayerProfileImageReference
                    {
                        ProfileOwnerUserId = OwnerUserId
                    });
                    await firstUpload;

                    Assert.ThrowsAsync<ProfileImageOperationException>(async () => await queuedUpload);
                }
                finally
                {
                    UserSession.Current.ClearSession();
                }
            }
        }

        private static IProfileImageClient CreateClientWithImage()
        {
            IProfileImageClient client = Substitute.For<IProfileImageClient>();
            client.SubscribeProfileImageChangesAsync(Arg.Any<int[]>()).Returns(Task.CompletedTask);
            client.GetPlayerProfileImagesAsync(Arg.Any<int[]>()).Returns(new[]
            {
                new PlayerProfileImageReference
                {
                    ProfileOwnerUserId = OwnerUserId,
                    ProfileImageId = DownloadedImageId
                }
            });
            client.GetProfileImageAsync(DownloadedImageId).Returns(new ProfileImageContent
            {
                ProfileImageId = DownloadedImageId,
                NormalizedProfileImageBytes = DownloadedImage
            });
            return client;
        }

        private static void ConfigureReferenceFailure(IProfileImageClient client)
        {
            client.GetPlayerProfileImagesAsync(Arg.Any<int[]>()).Returns(
                Task.FromException<PlayerProfileImageReference[]>(new ProfileImageOperationException()));
        }
    }
}
