using System.Threading.Tasks;

using Model.ProfileImageService;
using Model.Services;
using Model.Session;
using NSubstitute;
using NUnit.Framework;

namespace Client.Model.Tests
{
    [TestFixture]
    public sealed class TestsDeletedAccountCache
    {
        [Test]
        public async Task LoadProfileImageAsync_DeletedDuringDownload_DiscardsOldImageAsync()
        {
            const int accountUserId = 9;
            var imageId = new System.Guid("734b232b-ad92-4c9a-bb48-d64e111b28bb");
            var completion = new TaskCompletionSource<ProfileImageContent>();
            IProfileImageClient client = Substitute.For<IProfileImageClient>();
            IAccountAvailability availability = Substitute.For<IAccountAvailability>();
            client.GetPlayerProfileImagesAsync(Arg.Any<int[]>()).Returns(Task.FromResult(new[]
            {
                new PlayerProfileImageReference
                {
                    ProfileOwnerUserId = accountUserId,
                    ProfileImageId = imageId
                }
            }));
            client.GetProfileImageAsync(imageId).Returns(completion.Task);
            using (var cache = new ProfileImageCache(client))
            {
                cache.ObserveAccountAvailability(availability);
                Task<byte[]> download = cache.LoadProfileImageAsync(accountUserId);
                availability.IsAccountDeleted(accountUserId).Returns(true);
                availability.AccountDeleted += Raise.EventWith(new AccountDeletedEventArgs(accountUserId));

                completion.SetResult(new ProfileImageContent
                {
                    NormalizedProfileImageBytes = new byte[]
                    {
                        1, 2, 3
                    }
                });
                byte[] displayedBytes = await download;

                Assert.That(displayedBytes, Is.Null);
            }
        }
    }
}
