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
    public sealed class TestsLeaderboardPhotos
    {
        [Test]
        public void LoadLeaderboard_ValidPlayer_LoadsPhotoFromSharedCache()
        {
            byte[] photo = { 1, 2, 3 };
            IProfileImageCache cache = Substitute.For<IProfileImageCache>();
            cache.LoadProfileImageAsync(7).Returns(Task.FromResult(photo));
            using (ScoreBoardViewModel model = CreateModel(cache, 7))
            {
                model.LoadLeaderboardCommand.Execute(null);

                Assert.That(model.Rankings.Single().ProfileImage.ProfileImageBytes, Is.EqualTo(photo));
            }
        }

        [Test]
        public void LoadLeaderboard_PhotoUnavailable_UsesDefaultAvatar()
        {
            IProfileImageCache cache = Substitute.For<IProfileImageCache>();
            cache.LoadProfileImageAsync(7).Returns(Task.FromException<byte[]>(
                new ProfileImageOperationException("ImageConnectionUnavailable")));
            using (ScoreBoardViewModel model = CreateModel(cache, 7))
            {
                model.LoadLeaderboardCommand.Execute(null);

                Assert.That(model.Rankings.Single().ProfileImage.ProfileImageBytes, Is.Null);
            }
        }

        [Test]
        public void LoadLeaderboard_OlderServerWithoutIdentifier_DoesNotRequestPhoto()
        {
            IProfileImageCache cache = Substitute.For<IProfileImageCache>();
            using (ScoreBoardViewModel model = CreateModel(cache, 0))
            {
                model.LoadLeaderboardCommand.Execute(null);

                Assert.That(cache.ReceivedCalls(), Is.Empty);
            }
        }

        [Test]
        public void Dispose_LoadedRanking_ReleasesPhotoOnce()
        {
            IProfileImageCache cache = Substitute.For<IProfileImageCache>();
            using (ScoreBoardViewModel model = CreateModel(cache, 7))
            {
                model.LoadLeaderboardCommand.Execute(null);

                model.Dispose();
                model.Dispose();

                Assert.That(cache.ReceivedCalls().Count(call => call.GetMethodInfo().Name ==
                    nameof(IProfileImageCache.UnregisterPlayer)), Is.EqualTo(1));
            }
        }

        [Test]
        public void LoadLeaderboard_RefreshedRanking_ReleasesPreviousPhoto()
        {
            IProfileImageCache cache = Substitute.For<IProfileImageCache>();
            using (ScoreBoardViewModel model = CreateModel(cache, 7))
            {
                model.LoadLeaderboardCommand.Execute(null);

                model.LoadLeaderboardCommand.Execute(null);

                Assert.That(cache.ReceivedCalls().Count(call => call.GetMethodInfo().Name ==
                    nameof(IProfileImageCache.UnregisterPlayer)), Is.EqualTo(1));
            }
        }

        [Test]
        public void LoadLeaderboard_ClosedDuringRequest_DoesNotRegisterPhotos()
        {
            var completion = new TaskCompletionSource<PlayerProfileClientResult>();
            IPlayerProfileClient client = Substitute.For<IPlayerProfileClient>();
            client.GetExperienceLeaderboardAsync(Arg.Any<int>()).Returns(completion.Task);
            IProfileImageCache cache = Substitute.For<IProfileImageCache>();
            using (var model = new ScoreBoardViewModel(client, cache))
            {
                model.LoadLeaderboardCommand.Execute(null);
                model.Dispose();

                completion.SetResult(CreateResult(7));

                Assert.That(cache.ReceivedCalls(), Is.Empty);
            }
        }

        private static ScoreBoardViewModel CreateModel(IProfileImageCache cache, int profileOwnerUserId)
        {
            IPlayerProfileClient client = Substitute.For<IPlayerProfileClient>();
            client.GetExperienceLeaderboardAsync(Arg.Any<int>()).Returns(Task.FromResult(
                CreateResult(profileOwnerUserId)));
            return new ScoreBoardViewModel(client, cache);
        }

        private static PlayerProfileClientResult CreateResult(int profileOwnerUserId)
        {
            return new PlayerProfileClientResult
            {
                LeaderboardEntries = new[]
                {
                    new PlayerLeaderboardEntry
                    {
                        ProfileOwnerUserId = profileOwnerUserId,
                        Position = 1,
                        Username = "FixturePlayer"
                    }
                }
            };
        }
    }
}
