using System;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using Model.Services;
using Model.Session;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions.Ports;
using View.Views;
using ViewModel.Models;
using ViewModel.Services;
using ViewModel.ViewModels;

namespace Client.View.Tests
{
    [TestFixture]
    [Apartment(ApartmentState.STA)]
    [NonParallelizable]
    public sealed class TestsFriendsView
    {
        [Test]
        public void Loaded_PageSharesFactory_BindsCreatedViewModel()
        {
            ApplicationThemes.Load();
            FriendsViewModel viewModel = CreateFriendsViewModel();
            var container = new Grid();
            FriendsView.SetViewModelFactory(container, () => viewModel);
            var friendsView = new FriendsView();
            container.Children.Add(friendsView);

            object loadedDataContext = LoadDataContext(container, friendsView);

            Assert.That(loadedDataContext, Is.SameAs(viewModel));
        }

        private static object LoadDataContext(Grid container, FriendsView friendsView)
        {
            using (new ElementHost(container))
            {
                return friendsView.DataContext;
            }
        }

        private static FriendsViewModel CreateFriendsViewModel()
        {
            IUserSession userSession = Substitute.For<IUserSession>();
            var uiServices = new ViewModelUiContext(Substitute.For<INavigationService>(),
                Substitute.For<IDialogService>(), Substitute.For<ILoggerService>())
            {
                UserSession = userSession,
                PlayerProfiles = new PlayerProfileCommandGroup(new PlayerProfileCommandDependencyContext
                {
                    UserSession = userSession
                })
            };
            return new FriendsViewModel(uiServices, Substitute.For<IFriendshipSession>(),
                Substitute.For<ILobbySession>());
        }
    }
}
