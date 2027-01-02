using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Model.Services;
using Model.Session;
using NSubstitute;
using NUnit.Framework;
using TestSupport;
using View.Views;
using ViewModel.Constants;
using ViewModel.ViewModels;

namespace Client.View.Tests
{
    [TestFixture]
    [Apartment(ApartmentState.STA)]
    [NonParallelizable]
    public sealed class TestsCardSkinsWindow
    {
        private const string AccountSessionToken = "skins_window_session";
        private const string EquipButtonName = "EquipSkinButton";
        private const int CurrentLevel = 4;

        private CardSkinsViewModel _viewModel;
        private CardSkinsWindow _window;

        [SetUp]
        public void SetUp()
        {
            ApplicationThemes.Load();
            _viewModel = CreateViewModel();
            _window = new CardSkinsWindow(_viewModel);
            _viewModel.LoadSkinsCommand.Execute(null);
        }

        [TearDown]
        public void TearDown()
        {
            _viewModel.Dispose();
        }

        [TestCase(CardSkin.Silver, true)]
        [TestCase(CardSkin.Diamond, false)]
        public void SelectCommand_SelectedSkin_EnablesEquipButtonOnlyWhenUnlocked(CardSkin selectedSkin, bool isEnabled)
        {
            var equipButton = (Button)_window.FindName(EquipButtonName);
            FrameworkElement content = DetachContent();

            using (new ElementHost(content))
            {
                _viewModel.Skins.Single(skin => skin.Skin == selectedSkin).SelectCommand.Execute(null);

                Assert.That(equipButton.IsEnabled, Is.EqualTo(isEnabled));
            }
        }

        private FrameworkElement DetachContent()
        {
            var content = (FrameworkElement)_window.Content;
            _window.Content = null;
            content.DataContext = _viewModel;
            return content;
        }

        private static CardSkinsViewModel CreateViewModel()
        {
            IUserSession userSession = Substitute.For<IUserSession>();
            userSession.CurrentUser.Returns(new UserSessionData { AccountSessionToken = AccountSessionToken });
            IPlayerProfileClient playerProfileClient = Substitute.For<IPlayerProfileClient>();
            playerProfileClient.GetOwnProfileAsync(AccountSessionToken).Returns(
                Task.FromResult(CardSkinProfileFactory.CreateResult(CurrentLevel, (byte)CardSkin.Bronze)));
            return new CardSkinsViewModel(playerProfileClient, userSession);
        }
    }
}
