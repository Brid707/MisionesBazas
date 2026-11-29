using System;

namespace ViewModel.Services
{
    /// <summary>
    /// Groups collaborators required by <see cref="ViewModels.MatchObjectiveDraftViewModel"/>
    /// without exceeding three constructor parameters.
    /// </summary>
    public sealed class MatchObjectiveDraftContext
    {
        public MatchBoardSharedContext Shared { get; set; }

        public Func<bool> IsSpecialPreparationVisibleProvider { get; set; }

        public Func<bool> IsDisposedProvider { get; set; }
    }
}
