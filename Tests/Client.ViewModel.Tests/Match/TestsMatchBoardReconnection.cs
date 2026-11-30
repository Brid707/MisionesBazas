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
    public sealed class TestsMatchBoardReconnection
    {
        private const BindingFlags PrivateInstanceMembers = BindingFlags.Instance | BindingFlags.NonPublic;

        [TestCase("connected", true)]
        [TestCase("peerDisconnected", false)]
        [TestCase("localDisconnected", false)]
        [Apartment(ApartmentState.STA)]
        public void IsMatchInPlayableState_ReconnectionState_BlocksUntilConnected(string connectionState,
            bool shouldAllowPlay)
        {
            var snapshot = new PlayerMatchSnapshot
            {
                IsDealCompleted = false,
                Reconnection = new MatchReconnectionSnapshot
                {
                    IsWaitingForReconnection = connectionState == "peerDisconnected",
                    DisconnectedUserIds = new[] { 8 },
                    RemainingGraceSeconds = 60
                }
            };
            using (MatchBoardViewModel board = CreateBoard(snapshot))
            {
                board.Reconnection.ApplySnapshot(snapshot, false);
                if (connectionState == "localDisconnected")
                {
                    board.Reconnection.MarkLocalConnectionLost();
                }

                bool canPlay = (bool)typeof(MatchBoardViewModel)
                    .GetProperty("IsMatchInPlayableState", PrivateInstanceMembers).GetValue(board);

                Assert.That(canPlay, Is.EqualTo(shouldAllowPlay));
            }
        }

        private static MatchBoardViewModel CreateBoard(PlayerMatchSnapshot snapshot)
        {
            IMatchClient client = Substitute.For<IMatchClient>();
            var context = new MatchBoardContext("MERGE1", 7, client);
            var board = new MatchBoardViewModel(context, NullLoggerService.Instance);
            ((Timer)typeof(MatchBoardViewModel).GetField("_matchRefreshTimer", PrivateInstanceMembers)
                .GetValue(board)).Change(Timeout.Infinite, Timeout.Infinite);
            typeof(MatchBoardViewModel).GetField("_confirmedMatchSnapshot", PrivateInstanceMembers)
                .SetValue(board, snapshot);
            typeof(MatchBoardViewModel).GetField("_isMatchConnected", PrivateInstanceMembers).SetValue(board, true);
            return board;
        }
    }
}
