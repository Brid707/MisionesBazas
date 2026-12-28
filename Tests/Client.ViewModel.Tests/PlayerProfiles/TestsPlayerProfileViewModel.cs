using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Model.PlayerProfileService;
using Model.Services;
using NSubstitute;
using NUnit.Framework;
using ViewModel.ViewModels;

namespace Client.ViewModel.Tests
{
    [TestFixture]
    public sealed class TestsPlayerProfileViewModel
    {
        private const string ProfileErrorPrefix = "Profile_Error_";
        private const string ProfileUnavailableKey = "Profile_Error_ProfileUnavailable";
        private const string SampleUsername = "FixturePlayer";
        private const int SampleOwnerUserId = 7;
        private const int ExpectedUnregisterCount = 1;

        [TestCase(PlayerProfileFailureReason.AccessDenied)]
        [TestCase(PlayerProfileFailureReason.ProfileNotFound)]
        [TestCase(PlayerProfileFailureReason.ProfileUnavailable)]
        [Apartment(ApartmentState.STA)]
        public async Task LoadPublicProfileAsync_ReloadFailure_ClearsDetailsAsync(PlayerProfileFailureReason reason)
        {
            ProfileScenario scenario = CreateScenario();
            using (scenario.Model)
            {
                await ReloadWithFailureAsync(scenario, reason);

                Assert.That(scenario.Model.ProfileDetails, Is.Null);
            }
        }

        [TestCase(PlayerProfileFailureReason.AccessDenied)]
        [TestCase(PlayerProfileFailureReason.ProfileNotFound)]
        [TestCase(PlayerProfileFailureReason.ProfileUnavailable)]
        [Apartment(ApartmentState.STA)]
        public async Task LoadPublicProfileAsync_ReloadFailure_ClearsPhotoAsync(PlayerProfileFailureReason reason)
        {
            ProfileScenario scenario = CreateScenario();
            using (scenario.Model)
            {
                await ReloadWithFailureAsync(scenario, reason);

                Assert.That(scenario.Model.ProfileImage, Is.Null);
            }
        }

        [TestCase(PlayerProfileFailureReason.AccessDenied)]
        [TestCase(PlayerProfileFailureReason.ProfileNotFound)]
        [TestCase(PlayerProfileFailureReason.ProfileUnavailable)]
        [Apartment(ApartmentState.STA)]
        public async Task LoadPublicProfileAsync_ReloadFailure_ShowsFeedbackAsync(PlayerProfileFailureReason reason)
        {
            ProfileScenario scenario = CreateScenario();
            using (scenario.Model)
            {
                await ReloadWithFailureAsync(scenario, reason);

                Assert.That(scenario.Model.FeedbackResourceKey, Is.EqualTo(ProfileErrorPrefix + reason));
            }
        }

        [TestCase(PlayerProfileFailureReason.AccessDenied)]
        [TestCase(PlayerProfileFailureReason.ProfileNotFound)]
        [TestCase(PlayerProfileFailureReason.ProfileUnavailable)]
        [Apartment(ApartmentState.STA)]
        public async Task LoadPublicProfileAsync_ReloadFailure_AllowsReloadAsync(PlayerProfileFailureReason reason)
        {
            ProfileScenario scenario = CreateScenario();
            using (scenario.Model)
            {
                await ReloadWithFailureAsync(scenario, reason);

                Assert.That(scenario.Model.ReloadProfileCommand.CanExecute(null), Is.True);
            }
        }

        [TestCase(PlayerProfileFailureReason.AccessDenied)]
        [TestCase(PlayerProfileFailureReason.ProfileNotFound)]
        [TestCase(PlayerProfileFailureReason.ProfileUnavailable)]
        [Apartment(ApartmentState.STA)]
        public async Task LoadPublicProfileAsync_ReloadFailure_UnregistersPhotoAsync(PlayerProfileFailureReason reason)
        {
            ProfileScenario scenario = CreateScenario();
            using (scenario.Model)
            {
                await ReloadWithFailureAsync(scenario, reason);

                Assert.That(scenario.Cache.ReceivedCalls().Count(call => call.GetMethodInfo().Name
                    == nameof(IProfileImageCache.UnregisterPlayer)), Is.EqualTo(ExpectedUnregisterCount));
            }
        }

        [Test]
        [Apartment(ApartmentState.STA)]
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
        [Apartment(ApartmentState.STA)]
        public async Task LoadPublicProfileAsync_ClosedDuringLoad_DisablesReloadWhileLoadingAsync()
        {
            ProfileScenario scenario = CreateScenario();

            bool canReloadWhileLoading = await CanReloadWhenClosedDuringLoadAsync(scenario);

            Assert.That(canReloadWhileLoading, Is.False);
        }

        [Test]
        [Apartment(ApartmentState.STA)]
        public async Task LoadPublicProfileAsync_ClosedDuringLoad_IgnoresLateDetailsAsync()
        {
            ProfileScenario scenario = CreateScenario();

            await CanReloadWhenClosedDuringLoadAsync(scenario);

            Assert.That(scenario.Model.ProfileDetails, Is.Null);
        }

        [Test]
        [Apartment(ApartmentState.STA)]
        public async Task LoadPublicProfileAsync_ClosedDuringLoad_IgnoresLatePhotoAsync()
        {
            ProfileScenario scenario = CreateScenario();

            await CanReloadWhenClosedDuringLoadAsync(scenario);

            Assert.That(scenario.Model.ProfileImage, Is.Null);
        }

        [Test]
        [Apartment(ApartmentState.STA)]
        public async Task LoadPublicProfileAsync_ClosedDuringLoad_DoesNotRegisterPhotoAsync()
        {
            ProfileScenario scenario = CreateScenario();

            await CanReloadWhenClosedDuringLoadAsync(scenario);

            Assert.That(scenario.Cache.ReceivedCalls().Count(call => call.GetMethodInfo().Name
                == nameof(IProfileImageCache.RegisterPlayer)), Is.Zero);
        }

        [Test]
        [Apartment(ApartmentState.STA)]
        public async Task LoadPublicProfileAsync_EmptyResponse_ShowsUnavailableAsync()
        {
            ProfileScenario scenario = CreateScenario();
            scenario.Client.GetPublicProfileAsync(Arg.Any<PublicPlayerProfileLookup>())
                .Returns(Task.FromResult<PlayerProfileClientResult>(null));
            using (scenario.Model)
            {
                await scenario.Model.LoadPublicProfileAsync();

                Assert.That(scenario.Model.FeedbackResourceKey, Is.EqualTo(ProfileUnavailableKey));
            }
        }

        [Test]
        [Apartment(ApartmentState.STA)]
        public async Task LoadPublicProfileAsync_EmptyResponse_ReleasesBusyAsync()
        {
            ProfileScenario scenario = CreateScenario();
            scenario.Client.GetPublicProfileAsync(Arg.Any<PublicPlayerProfileLookup>())
                .Returns(Task.FromResult<PlayerProfileClientResult>(null));
            using (scenario.Model)
            {
                await scenario.Model.LoadPublicProfileAsync();

                Assert.That(scenario.Model.IsBusy, Is.False);
            }
        }

        private static async Task ReloadWithFailureAsync(ProfileScenario scenario, PlayerProfileFailureReason reason)
        {
            await scenario.Model.LoadPublicProfileAsync();
            scenario.Client.GetPublicProfileAsync(Arg.Any<PublicPlayerProfileLookup>())
                .Returns(Task.FromResult(new PlayerProfileClientResult
                {
                    FailureReason = reason
                }));
            await scenario.Model.LoadPublicProfileAsync();
        }

        private static async Task<bool> CanReloadWhenClosedDuringLoadAsync(ProfileScenario scenario)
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
                    ProfileOwnerUserId = SampleOwnerUserId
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
                    ProfileOwnerUserId = SampleOwnerUserId,
                    Username = SampleUsername
                }
            }));
            return new ProfileScenario
            {
                Client = client,
                Cache = cache,
                Model = new PlayerProfileViewModel(client, cache, new PublicPlayerProfileLookup
                {
                    ProfileOwnerUserId = SampleOwnerUserId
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
