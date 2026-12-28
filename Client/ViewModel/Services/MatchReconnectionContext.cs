using System;
using System.Threading;
using System.Threading.Tasks;
using Model.GameServices;
using Model.Services;

namespace ViewModel.Services
{
    /// <summary>
    /// Groups callbacks and services required by <see cref="ViewModels.MatchReconnectionViewModel"/>.
    /// </summary>
    public sealed class MatchReconnectionContext
    {
        public Func<PlayerMatchSnapshot> SnapshotProvider { get; set; }

        public Func<int, string> ParticipantNameResolver { get; set; }

        public Func<Task> SynchronizeMatchAction { get; set; }

        public SynchronizationContext UiContext { get; set; }

        public INetworkConnectivityMonitor NetworkMonitor { get; set; }
    }
}
