using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Model.Services;
using NSubstitute;
using NUnit.Framework;
using ViewModel.ViewModels;

namespace Client.ViewModel.Tests
{
    [TestFixture]
    public sealed class TestsProfileImageViewModel
    {
        [Test]
        [Apartment(ApartmentState.STA)]
        public void ProfileImageViewModel_UnavailablePhoto_UsesDefaultImage()
        {
            IProfileImageCache cache = CreateCache();
            cache.LoadProfileImageAsync(7).Returns(Task
                .FromException<byte[]>(new ProfileImageOperationException("ImageConnectionUnavailable")));
            var model = new ProfileImageViewModel(7, cache);
            byte[] profileImageBytes = model.ProfileImageBytes;

            model.Dispose();

            Assert.That(profileImageBytes, Is.Null);
        }

        [Test]
        [Apartment(ApartmentState.STA)]
        public void ProfileImageViewModel_UnavailablePhoto_UnregistersPhotoOnClose()
        {
            IProfileImageCache cache = CreateCache();
            cache.LoadProfileImageAsync(7).Returns(Task
                .FromException<byte[]>(new ProfileImageOperationException("ImageConnectionUnavailable")));
            var model = new ProfileImageViewModel(7, cache);

            model.Dispose();

            Assert.That(cache.ReceivedCalls().Count(call => call.GetMethodInfo().Name
                == nameof(IProfileImageCache.UnregisterPlayer)), Is.EqualTo(1));
        }

        private static IProfileImageCache CreateCache()
        {
            IProfileImageCache cache = Substitute.For<IProfileImageCache>();
            cache.LoadProfileImageAsync(Arg.Any<int>()).Returns(Task.FromResult<byte[]>(null));
            return cache;
        }
    }
}
