using System.Linq;
using Model.Services;
using Model.Session;
using NSubstitute;
using NUnit.Framework;
using View.Properties.Langs;
using ViewModel.ViewModels;

namespace Client.View.Tests
{
    [TestFixture]
    public sealed class TestsCardSkinsResources
    {
        [Test]
        public void GetString_EverySkinKey_ReturnsLocalizedText()
        {
            using (var viewModel = new CardSkinsViewModel(Substitute.For<IPlayerProfileClient>(),
                Substitute.For<IUserSession>()))
            {
                string[] untranslatedKeys = viewModel.Skins
                    .SelectMany(skin => new[] { skin.DisplayNameKey, skin.DescriptionKey })
                    .Where(key => CardSkinsResources.GetString(key) == key).ToArray();

                Assert.That(untranslatedKeys, Is.Empty);
            }
        }
    }
}
