using System;
using System.Threading.Tasks;
using Model.GameServices;
using Model.Services;

namespace ViewModel.Services
{
    /// <summary>
    /// Groups collaborators required by <see cref="ViewModels.MatchDepartureResolutionViewModel"/>
    /// without exceeding three constructor parameters.
    /// </summary>
    public sealed class MatchDepartureResolutionContext
    {
        public string LobbyCode { get; set; }

        public int ParticipantUserId { get; set; }

        public IMatchClient MatchClient { get; set; }

        public Func<PlayerMatchSnapshot> SnapshotProvider { get; set; }

        public Func<long> MatchStateVersionProvider { get; set; }

        public Func<bool> CanSubmitMatchRequestProvider { get; set; }

        public Func<int, string> ParticipantNameResolver { get; set; }

        public Func<Task> SynchronizeMatchAction { get; set; }

        public Action<string> SetFeedbackAction { get; set; }
    }
}
