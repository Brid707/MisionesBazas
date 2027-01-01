using System;
using System.Threading;
using System.Windows;
using Model.Services;
using Model.Session;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions.Ports;
using View.Views;
using ViewModel.Services;
using ViewModel.ViewModels;

namespace Client.View.Tests
{
    [TestFixture]
    [Apartment(ApartmentState.STA)]
    [NonParallelizable]
    public sealed class TestsLobbyPage
    {
        private const string LobbyCode = "LBY14";
        private const string ThemeAddressFormat = "/{0};component/Themes/{1}.xaml";
        private const int HostUserId = 101;
        private const int GuestUserId = 102;
        private const long FirstStateVersion = 1;
        private const long SecondStateVersion = 2;

        private static readonly string[] ThemeNames =
        {
            "Colors", "DialogStyles", "ProfileImages", "PlayerProfileStyles", "AccountCredentialStyles", "GameBranding"
        };

        [Test]
        public void Unloaded_PlayerLeavesAfterwards_UpdatesParticipants()
        {
            LoadApplicationThemes();
            ILobbyClient lobbyClient = Substitute.For<ILobbyClient>();
            using LobbyViewModel viewModel = CreateLobbyViewModel(lobbyClient);
            var lobbyPage = new LobbyPage(viewModel);

            lobbyPage.RaiseEvent(new RoutedEventArgs(FrameworkElement.UnloadedEvent, lobbyPage));
            lobbyClient.LobbyStateChanged += Raise.EventWith(new LobbyStateChangedEventArgs(
                CreateLobby(SecondStateVersion, HostUserId)));

            Assert.That(viewModel.Players.Count, Is.EqualTo(1));
        }

        private static void LoadApplicationThemes()
        {
            Application application = Application.Current ?? new Application();
            string assemblyName = typeof(LobbyPage).Assembly.GetName().Name;
            foreach (string themeName in ThemeNames)
            {
                var themeAddress = new Uri(string.Format(ThemeAddressFormat, assemblyName, themeName),
                    UriKind.Relative);
                application.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = themeAddress });
            }
        }

        private static LobbyViewModel CreateLobbyViewModel(ILobbyClient lobbyClient)
        {
            Lobby lobby = CreateLobby(FirstStateVersion, HostUserId, GuestUserId);
            ILobbySession lobbySession = Substitute.For<ILobbySession>();
            lobbySession.Client.Returns(lobbyClient);
            lobbySession.CurrentLobby.Returns(lobby);
            IUserSession userSession = Substitute.For<IUserSession>();
            userSession.EnsureActiveUserId().Returns(HostUserId);
            INetworkConnectivityMonitor networkMonitor = Substitute.For<INetworkConnectivityMonitor>();
            networkMonitor.IsNetworkAvailable.Returns(true);
            var uiServices = new ViewModelUiContext(Substitute.For<INavigationService>(),
                Substitute.For<IDialogService>(), Substitute.For<ILoggerService>())
            {
                UserSession = userSession,
                NetworkMonitor = networkMonitor
            };
            return new LobbyViewModel(uiServices, lobbySession, Substitute.For<IChatModerationPresenter>());
        }

        private static Lobby CreateLobby(long stateVersion, params int[] participantUserIds)
        {
            return new Lobby
            {
                LobbyCode = LobbyCode,
                HostUserId = HostUserId,
                StateVersion = stateVersion,
                IsChatSendingAvailable = true,
                Players = Array.ConvertAll(participantUserIds, participantUserId => new LobbyPlayer
                {
                    IdUser = participantUserId,
                    IsHost = participantUserId == HostUserId
                })
            };
        }
    }
}
