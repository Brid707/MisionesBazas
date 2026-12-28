using System.Linq;
using System.Threading.Tasks;
using Model.ProfileImageService;
using Model.Services;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Client.Model.Tests.ProfileImages
{
    [TestFixture]
    public sealed class TestsProfileImageCache
    {
        private const int OwnerUserId = 7;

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
    }
}
