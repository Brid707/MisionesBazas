using System.Configuration;
using System.Reflection;
using System.ServiceModel;
using System.Threading.Tasks;
using System;
using Model.PlayerProfileService;
using Model.Services;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions.Ports;
using ViewModel.ViewModels;

namespace Client.ViewModel.Tests
{
    [TestFixture]
    public sealed class TestsPublicProfileFailures
    {
        [TestCase(PlayerProfileFailureReason.AccessDenied)]
        [TestCase(PlayerProfileFailureReason.ProfileNotFound)]
        [TestCase(PlayerProfileFailureReason.ProfileUnavailable)]
        [Apartment(System.Threading.ApartmentState.STA)]
        public async Task ReloadFailure_RemovesPreviousProfileAndPhoto(PlayerProfileFailureReason reason)
        {
            var client = Substitute.For<IPlayerProfileClient>();
            var cache = CreateCache();
            client.GetPublicProfileAsync(Arg.Any<PublicPlayerProfileLookup>()).Returns(Task.FromResult(
                new PlayerProfileClientResult { PublicProfile = new PublicPlayerProfileDetails
                { ProfileOwnerUserId = 7, Username = "FixturePlayer" } }));
            using (var model = new PlayerProfileViewModel(client, cache,
                new PublicPlayerProfileLookup { ProfileOwnerUserId = 7 }))
            {
                await model.LoadPublicProfileAsync();
                Assert.That(model.ProfileDetails, Is.Not.Null);
                client.GetPublicProfileAsync(Arg.Any<PublicPlayerProfileLookup>()).Returns(Task.FromResult(
                    new PlayerProfileClientResult { FailureReason = reason }));
                await model.LoadPublicProfileAsync();
                Assert.That(model.ProfileDetails, Is.Null);
                Assert.That(model.ProfileImage, Is.Null);
                Assert.That(model.FeedbackResourceKey, Is.EqualTo("Profile_Error_" + reason));
                Assert.That(model.ReloadProfileCommand.CanExecute(null), Is.True);
                cache.Received(1).UnregisterPlayer(7);
            }
        }

        [Test]
        [Apartment(System.Threading.ApartmentState.STA)]
        public async Task CloseWhileLoading_DoesNotApplyLateProfileOrRegisterPhoto()
        {
            var completion = new TaskCompletionSource<PlayerProfileClientResult>();
            var client = Substitute.For<IPlayerProfileClient>();
            var cache = CreateCache();
            client.GetPublicProfileAsync(Arg.Any<PublicPlayerProfileLookup>()).Returns(completion.Task);
            var model = new PlayerProfileViewModel(client, cache,
                new PublicPlayerProfileLookup { ProfileOwnerUserId = 7 });
            Task loading = model.LoadPublicProfileAsync();
            Assert.That(model.ReloadProfileCommand.CanExecute(null), Is.False);
            model.Dispose();
            completion.SetResult(new PlayerProfileClientResult
            {
                PublicProfile = new PublicPlayerProfileDetails { ProfileOwnerUserId = 7 }
            });
            await loading;
            Assert.That(model.ProfileDetails, Is.Null);
            Assert.That(model.ProfileImage, Is.Null);
            cache.DidNotReceive().RegisterPlayer(Arg.Any<int>());
        }

        [Test]
        [Apartment(System.Threading.ApartmentState.STA)]
        public async Task EmptyResponse_ShowsUnavailableWithoutCrashing()
        {
            var client = Substitute.For<IPlayerProfileClient>();
            client.GetPublicProfileAsync(Arg.Any<PublicPlayerProfileLookup>())
                .Returns(Task.FromResult<PlayerProfileClientResult>(null));
            using (var model = new PlayerProfileViewModel(client, CreateCache(),
                new PublicPlayerProfileLookup { ProfileOwnerUserId = 7 }))
            {
                await model.LoadPublicProfileAsync();
                Assert.That(model.FeedbackResourceKey, Is.EqualTo("Profile_Error_ProfileUnavailable"));
                Assert.That(model.IsBusy, Is.False);
            }
        }

        [Test]
        [Apartment(System.Threading.ApartmentState.STA)]
        public void Photo_LoadUnavailable_UsesDefaultImageAndReleasesSubscription()
        {
            var cache = CreateCache();
            cache.LoadProfileImageAsync(7).Returns(Task.FromException<byte[]>(
                new ProfileImageOperationException("ImageConnectionUnavailable")));
            using (var model = new ProfileImageViewModel(7, cache))
            {
                Assert.That(model.ProfileImageBytes, Is.Null);
            }
            cache.Received(1).UnregisterPlayer(7);
        }

        private static IProfileImageCache CreateCache()
        {
            var cache = Substitute.For<IProfileImageCache>();
            cache.LoadProfileImageAsync(Arg.Any<int>()).Returns(Task.FromResult<byte[]>(null));
            return cache;
        }
    }
}
