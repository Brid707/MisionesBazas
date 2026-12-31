using System.Reflection;
using System.Threading;
using Model.GameServices;
using Model.Services;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions;
using ViewModel.Services;
using ViewModel.ViewModels;

namespace Client.ViewModel.Tests
{
    [TestFixture]
    public sealed class TestsMatchBoardViewModel
    {
        private const string ConnectedState = "connected";
        private const string PeerDisconnectedState = "peerDisconnected";
        private const string LocalDisconnectedState = "localDisconnected";
        private const string LobbyCode = "MERGE1";
        private const string PlayableStatePropertyName = "IsMatchInPlayableState";
        private const string RefreshTimerFieldName = "_matchRefreshTimer";
        private const string ConfirmedSnapshotFieldName = "_confirmedMatchSnapshot";
        private const string MatchConnectedFieldName = "_isMatchConnected";
        private const int LocalUserId = 7;
        private const int DisconnectedUserId = 8;
        private const int DefaultRemainingGraceSeconds = 60;
        private const BindingFlags PrivateInstanceMembers = BindingFlags.Instance | BindingFlags.NonPublic;

        [TestCase(ConnectedState, true)]
        [TestCase(PeerDisconnectedState, false)]
        [TestCase(LocalDisconnectedState, false)]
        [Apartment(ApartmentState.STA)]
        public void IsMatchInPlayableState_ReconnectionState_BlocksUntilConnected(string connectionState,
            bool shouldAllowPlay)
        {
            var snapshot = new PlayerMatchSnapshot
            {
                IsDealCompleted = false,
                Reconnection = new MatchReconnectionSnapshot
                {
                    IsWaitingForReconnection = connectionState == PeerDisconnectedState,
                    DisconnectedUserIds = new[] { DisconnectedUserId },
                    RemainingGraceSeconds = DefaultRemainingGraceSeconds
                }
            };
            using (MatchBoardViewModel board = CreateBoard(snapshot))
            {
                board.Reconnection.ApplySnapshot(snapshot, false);
                if (connectionState == LocalDisconnectedState)
                {
                    board.Reconnection.MarkLocalConnectionLost();
                }

                bool canPlay = (bool)typeof(MatchBoardViewModel)
                    .GetProperty(PlayableStatePropertyName, PrivateInstanceMembers).GetValue(board);

                Assert.That(canPlay, Is.EqualTo(shouldAllowPlay));
            }
        }

        private static MatchBoardViewModel CreateBoard(PlayerMatchSnapshot snapshot)
        {
            IMatchClient client = Substitute.For<IMatchClient>();
            INetworkConnectivityMonitor networkMonitor = Substitute.For<INetworkConnectivityMonitor>();
            networkMonitor.IsNetworkAvailable.Returns(true);
            var context = new MatchBoardContext(LobbyCode, LocalUserId, client)
            {
                NetworkMonitor = networkMonitor
            };
            var board = new MatchBoardViewModel(context, NullLoggerService.Instance);
            ((Timer)typeof(MatchBoardViewModel).GetField(RefreshTimerFieldName, PrivateInstanceMembers)
                .GetValue(board)).Change(Timeout.Infinite, Timeout.Infinite);
            typeof(MatchBoardViewModel).GetField(ConfirmedSnapshotFieldName, PrivateInstanceMembers)
                .SetValue(board, snapshot);
            typeof(MatchBoardViewModel).GetField(MatchConnectedFieldName, PrivateInstanceMembers)
                .SetValue(board, true);
            return board;
        }
    }
}
