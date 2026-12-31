using System.Threading;
using System.Windows.Controls;
using Model.Services;
using NSubstitute;
using NUnit.Framework;
using View.Controls;
using ViewModel.ViewModels;

namespace Client.View.Tests
{
    [TestFixture]
    [Apartment(ApartmentState.STA)]
    public sealed class TestsPlayerProfileAvatar
    {
        private const int ProfileOwnerUserId = 7;

        [Test]
        public void Loaded_ContainerSharesFactory_ShowsOwnerImage()
        {
            var avatar = new PlayerProfileAvatar { ProfileOwnerUserId = ProfileOwnerUserId };
            var container = new Grid();
            container.Children.Add(avatar);
            PlayerProfileAvatar.SetImageFactory(container, CreateProfileImage);

            object loadedContent = LoadAvatarContent(container, avatar);

            Assert.That(loadedContent, Is.InstanceOf<ProfileImageViewModel>());
        }

        [Test]
        public void Loaded_WithoutFactory_RemainsEmpty()
        {
            var avatar = new PlayerProfileAvatar { ProfileOwnerUserId = ProfileOwnerUserId };
            var container = new Grid();
            container.Children.Add(avatar);

            object loadedContent = LoadAvatarContent(container, avatar);

            Assert.That(loadedContent, Is.Null);
        }

        private static object LoadAvatarContent(Grid container, PlayerProfileAvatar avatar)
        {
            using (new ElementHost(container))
            {
                return avatar.Content;
            }
        }

        private static ProfileImageViewModel CreateProfileImage(int profileOwnerUserId)
        {
            return new ProfileImageViewModel(profileOwnerUserId, Substitute.For<IProfileImageCache>());
        }
    }
}
