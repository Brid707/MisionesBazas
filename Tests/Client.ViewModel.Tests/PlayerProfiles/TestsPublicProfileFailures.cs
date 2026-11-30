using System.Linq;
using System.Threading.Tasks;

using Model.PlayerProfileService;
using Model.Services;
using NSubstitute;
using NUnit.Framework;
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
        public async Task LoadPublicProfileAsync_ReloadFailure_ClearsPreviousDetailsAsync(
            PlayerProfileFailureReason reason)
        {
            ProfileScenario scenario = CreateScenario();
            using (scenario.Model)
            {
                await scenario.Model.LoadPublicProfileAsync();
                scenario.Client.GetPublicProfileAsync(Arg.Any<PublicPlayerProfileLookup>()).Returns(Task
                    .FromResult(new PlayerProfileClientResult
                {
                    FailureReason = reason
                }));

                await scenario.Model.LoadPublicProfileAsync();

                Assert.That(scenario.Model.ProfileDetails, Is.Null);
            }
        }

        [TestCase(PlayerProfileFailureReason.AccessDenied)]
        [TestCase(PlayerProfileFailureReason.ProfileNotFound)]
        [TestCase(PlayerProfileFailureReason.ProfileUnavailable)]
        [Apartment(System.Threading.ApartmentState.STA)]
        public async Task LoadPublicProfileAsync_ReloadFailure_ClearsPreviousImageAsync(
            PlayerProfileFailureReason reason)
        {
            ProfileScenario scenario = CreateScenario();
            using (scenario.Model)
            {
                await scenario.Model.LoadPublicProfileAsync();
                scenario.Client.GetPublicProfileAsync(Arg.Any<PublicPlayerProfileLookup>()).Returns(Task
                    .FromResult(new PlayerProfileClientResult
                {
                    FailureReason = reason
                }));

                await scenario.Model.LoadPublicProfileAsync();

                Assert.That(scenario.Model.ProfileImage, Is.Null);
            }
        }

        [TestCase(PlayerProfileFailureReason.AccessDenied)]
        [TestCase(PlayerProfileFailureReason.ProfileNotFound)]
        [TestCase(PlayerProfileFailureReason.ProfileUnavailable)]
        [Apartment(System.Threading.ApartmentState.STA)]
        public async Task LoadPublicProfileAsync_ReloadFailure_SelectsFailureFeedbackAsync(
            PlayerProfileFailureReason reason)
        {
            ProfileScenario scenario = CreateScenario();
            using (scenario.Model)
            {
                await scenario.Model.LoadPublicProfileAsync();
                scenario.Client.GetPublicProfileAsync(Arg.Any<PublicPlayerProfileLookup>()).Returns(Task
                    .FromResult(new PlayerProfileClientResult
                {
                    FailureReason = reason
                }));

                await scenario.Model.LoadPublicProfileAsync();

                Assert.That(scenario.Model.FeedbackResourceKey, Is.EqualTo("Profile_Error_" + reason));
            }
        }

        [TestCase(PlayerProfileFailureReason.AccessDenied)]
        [TestCase(PlayerProfileFailureReason.ProfileNotFound)]
        [TestCase(PlayerProfileFailureReason.ProfileUnavailable)]
        [Apartment(System.Threading.ApartmentState.STA)]
        public async Task LoadPublicProfileAsync_ReloadFailure_AllowsManualReloadAsync(
            PlayerProfileFailureReason reason)
        {
            ProfileScenario scenario = CreateScenario();
            using (scenario.Model)
            {
                await scenario.Model.LoadPublicProfileAsync();
                scenario.Client.GetPublicProfileAsync(Arg.Any<PublicPlayerProfileLookup>()).Returns(Task
                    .FromResult(new PlayerProfileClientResult
                {
                    FailureReason = reason
                }));

                await scenario.Model.LoadPublicProfileAsync();

                Assert.That(scenario.Model.ReloadProfileCommand.CanExecute(null), Is.True);
            }
        }

        [TestCase(PlayerProfileFailureReason.AccessDenied)]
        [TestCase(PlayerProfileFailureReason.ProfileNotFound)]
        [TestCase(PlayerProfileFailureReason.ProfileUnavailable)]
        [Apartment(System.Threading.ApartmentState.STA)]
        public async Task LoadPublicProfileAsync_ReloadFailure_UnregistersPreviousPhotoAsync(
            PlayerProfileFailureReason reason)
        {
            ProfileScenario scenario = CreateScenario();
            using (scenario.Model)
            {
                await scenario.Model.LoadPublicProfileAsync();
                scenario.Client.GetPublicProfileAsync(Arg.Any<PublicPlayerProfileLookup>()).Returns(Task
                    .FromResult(new PlayerProfileClientResult
                {
                    FailureReason = reason
                }));

                await scenario.Model.LoadPublicProfileAsync();

                Assert.That(scenario.Cache.ReceivedCalls().Count(call => call.GetMethodInfo().Name
                    == nameof(IProfileImageCache.UnregisterPlayer)), Is.EqualTo(1));
            }
        }

        [Test]
        [Apartment(System.Threading.ApartmentState.STA)]
        public async Task LoadPublicProfileAsync_ValidProfile_LoadsDetailsAsync()
        {
            ProfileScenario scenario = CreateScenario();
            using (scenario.Model)
            {

                await scenario.Model.LoadPublicProfileAsync();

                Assert.That(scenario.Model.ProfileDetails, Is.Not.Null);
            }
        }

        [Test]
        [Apartment(System.Threading.ApartmentState.STA)]
        public async Task LoadPublicProfileAsync_ClosedDuringLoad_BlocksReloadWhileLoadingAsync()
        {
            ProfileScenario scenario = CreateScenario();

            bool canReloadWhileLoading = await CloseDuringLoadAsync(scenario);

            Assert.That(canReloadWhileLoading, Is.False);
        }

        [Test]
        [Apartment(System.Threading.ApartmentState.STA)]
        public async Task LoadPublicProfileAsync_ClosedDuringLoad_DoesNotApplyLateDetailsAsync()
        {
            ProfileScenario scenario = CreateScenario();

            bool canReloadWhileLoading = await CloseDuringLoadAsync(scenario);

            Assert.That(scenario.Model.ProfileDetails, Is.Null);
        }

        [Test]
        [Apartment(System.Threading.ApartmentState.STA)]
        public async Task LoadPublicProfileAsync_ClosedDuringLoad_DoesNotApplyLatePhotoAsync()
        {
            ProfileScenario scenario = CreateScenario();

            bool canReloadWhileLoading = await CloseDuringLoadAsync(scenario);

            Assert.That(scenario.Model.ProfileImage, Is.Null);
        }

        [Test]
        [Apartment(System.Threading.ApartmentState.STA)]
        public async Task LoadPublicProfileAsync_ClosedDuringLoad_DoesNotRegisterLatePhotoAsync()
        {
            ProfileScenario scenario = CreateScenario();

            bool canReloadWhileLoading = await CloseDuringLoadAsync(scenario);

            Assert.That(scenario.Cache.ReceivedCalls().Count(call => call.GetMethodInfo().Name
                == nameof(IProfileImageCache.RegisterPlayer)), Is.Zero);
        }

        [Test]
        [Apartment(System.Threading.ApartmentState.STA)]
        public async Task LoadPublicProfileAsync_EmptyResponse_ShowsUnavailableFeedbackAsync()
        {
            ProfileScenario scenario = CreateScenario();
            scenario.Client.GetPublicProfileAsync(Arg.Any<PublicPlayerProfileLookup>()).Returns(Task
                .FromResult<PlayerProfileClientResult>(null));
            using (scenario.Model)
            {

                await scenario.Model.LoadPublicProfileAsync();

                Assert.That(scenario.Model.FeedbackResourceKey, Is.EqualTo("Profile_Error_ProfileUnavailable"));
            }
        }

        [Test]
        [Apartment(System.Threading.ApartmentState.STA)]
        public async Task LoadPublicProfileAsync_EmptyResponse_ReleasesBusyStateAsync()
        {
            ProfileScenario scenario = CreateScenario();
            scenario.Client.GetPublicProfileAsync(Arg.Any<PublicPlayerProfileLookup>()).Returns(Task
                .FromResult<PlayerProfileClientResult>(null));
            using (scenario.Model)
            {

                await scenario.Model.LoadPublicProfileAsync();

                Assert.That(scenario.Model.IsBusy, Is.False);
            }
        }

        [Test]
        [Apartment(System.Threading.ApartmentState.STA)]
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
        [Apartment(System.Threading.ApartmentState.STA)]
        public void ProfileImageViewModel_UnavailablePhoto_UnregistersPhotoOnClose()
        {
            IProfileImageCache cache = CreateCache();
            cache.LoadProfileImageAsync(7).Returns(Task
                .FromException<byte[]>(new ProfileImageOperationException("ImageConnectionUnavailable")));
            var model = new ProfileImageViewModel(7, cache);
            byte[] profileImageBytes = model.ProfileImageBytes;

            model.Dispose();

            Assert.That(cache.ReceivedCalls().Count(call => call.GetMethodInfo().Name == nameof(IProfileImageCache
                .UnregisterPlayer)), Is.EqualTo(1));
        }

        private static async Task<bool> CloseDuringLoadAsync(ProfileScenario scenario)
        {
            var completion = new TaskCompletionSource<PlayerProfileClientResult>();
            scenario.Client.GetPublicProfileAsync(Arg.Any<PublicPlayerProfileLookup>()).Returns(completion.Task);
            Task loading = scenario.Model.LoadPublicProfileAsync();
            bool canReloadWhileLoading = scenario.Model.ReloadProfileCommand.CanExecute(null);
            scenario.Model.Dispose();
            completion.SetResult(new PlayerProfileClientResult
            {
                PublicProfile = new PublicPlayerProfileDetails
                {
                    ProfileOwnerUserId = 7
                }
            });
            await loading;
            return canReloadWhileLoading;
        }

        private static ProfileScenario CreateScenario()
        {
            IPlayerProfileClient client = Substitute.For<IPlayerProfileClient>();
            IProfileImageCache cache = CreateCache();
            client.GetPublicProfileAsync(Arg.Any<PublicPlayerProfileLookup>()).Returns(Task
                .FromResult(new PlayerProfileClientResult
            {
                PublicProfile = new PublicPlayerProfileDetails
                {
                    ProfileOwnerUserId = 7,
                    Username = "FixturePlayer"
                }
            }));
            return new ProfileScenario

            {
                Client = client,
                Cache = cache,
                Model = new PlayerProfileViewModel(client, cache, new PublicPlayerProfileLookup
                {
                    ProfileOwnerUserId = 7
                })
            };
        }

        private static IProfileImageCache CreateCache()
        {
            IProfileImageCache cache = Substitute.For<IProfileImageCache>();
            cache.LoadProfileImageAsync(Arg.Any<int>()).Returns(Task.FromResult<byte[]>(null));
            return cache;
        }

        private sealed class ProfileScenario
        {
            public IPlayerProfileClient Client { get; set; }
            public IProfileImageCache Cache { get; set; }
            public PlayerProfileViewModel Model { get; set; }
        }
    }
}
