using System;
using System.Collections.ObjectModel;
using ViewModel.ViewModels;

namespace ViewModel.Services
{
    /// <summary>
    /// Groups collaborators required by <see cref="ViewModels.MatchRadioCommunicationViewModel"/>
    /// without exceeding three constructor parameters.
    /// </summary>
    public sealed class MatchRadioCommunicationContext
    {
        public MatchBoardSharedContext Shared { get; set; }

        public Func<bool> IsMatchInPlayableStateProvider { get; set; }

        public Func<bool> IsDistressSignalInProgressProvider { get; set; }

        public Func<bool> IsMissionAttemptFinishedProvider { get; set; }

        public Func<bool> IsMissionPreparationCompleteProvider { get; set; }

        public Func<bool> HasLocalPlayerCommunicatedProvider { get; set; }

        public ObservableCollection<HandCardViewModel> OwnHandCards { get; set; }

        public Action OnFeedbackChanged { get; set; }
    }
}
