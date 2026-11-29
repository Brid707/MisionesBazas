using System;

namespace ViewModel.Services
{
    /// <summary>
    /// Groups collaborators required by <see cref="ViewModels.MatchDistressViewModel"/>
    /// without exceeding three constructor parameters.
    /// </summary>
    public sealed class MatchDistressContext
    {
        public MatchBoardSharedContext Shared { get; set; }

        public Func<bool> IsDisposedProvider { get; set; }

        public Func<bool> IsMatchConnectedProvider { get; set; }

        public Func<bool> IsMissionPreparationCompleteProvider { get; set; }

        public Func<bool> IsMissionAttemptFinishedProvider { get; set; }

        public Action<string> SetFeedbackAction { get; set; }
    }
}
