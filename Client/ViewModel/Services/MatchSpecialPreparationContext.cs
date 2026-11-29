using ViewModel.ViewModels;

namespace ViewModel.Services
{
    /// <summary>
    /// Groups collaborators required by <see cref="ViewModels.MatchSpecialPreparationViewModel"/>
    /// without exceeding three constructor parameters.
    /// </summary>
    public sealed class MatchSpecialPreparationContext
    {
        public MatchBoardSharedContext Shared { get; set; }

        public MatchFinalPreparationViewModel FinalPreparation { get; set; }
    }
}
