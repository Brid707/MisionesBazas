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
        private const int HostUserId = 101;
        private const int GuestUserId = 102;
        private const long FirstStateVersion = 1;
        private const long SecondStateVersion = 2;

        [Test]
        public void Unloaded_PlayerLeavesAfterwards_UpdatesParticipants()
        {
            ApplicationThemes.Load();
            ILobbyClient lobbyClient = Substitute.For<ILobbyClient>();
            using LobbyViewModel viewModel = CreateLobbyViewModel(lobbyClient);
            var lobbyPage = new LobbyPage(viewModel);

            lobbyPage.RaiseEvent(new RoutedEventArgs(FrameworkElement.UnloadedEvent, lobbyPage));
            lobbyClient.LobbyStateChanged += Raise.EventWith(new LobbyStateChangedEventArgs(
                CreateLobby(SecondStateVersion, HostUserId)));

            Assert.That(viewModel.Players.Count, Is.EqualTo(1));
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
