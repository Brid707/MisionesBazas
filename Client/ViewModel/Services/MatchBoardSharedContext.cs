using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Model.GameServices;
using ViewModel.ViewModels;

namespace ViewModel.Services
{
    /// <summary>
    /// Groups match identity, snapshot callbacks, and seated participants shared across
    /// <see cref="MatchBoardViewModel"/> child ViewModels.
    /// </summary>
    public sealed class MatchBoardSharedContext
    {
        public MatchBoardContext BoardContext { get; set; }

        public Func<PlayerMatchSnapshot> SnapshotProvider { get; set; }

        public Func<long> MatchStateVersionProvider { get; set; }

        public Func<bool> CanSubmitMatchRequestProvider { get; set; }

        public Func<int, string> ParticipantNameResolver { get; set; }

        public Func<Task> SynchronizeMatchAction { get; set; }

        public List<LobbyPlayerItemViewModel> SeatedPlayers { get; set; }
    }
}
