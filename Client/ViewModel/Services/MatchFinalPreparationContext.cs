using System;
using System.Collections.ObjectModel;
using Model.GameServices;
using ViewModel.ViewModels;

namespace ViewModel.Services
{
    /// <summary>
    /// Groups collaborators required by <see cref="ViewModels.MatchFinalPreparationViewModel"/>
    /// without exceeding three constructor parameters.
    /// </summary>
    public sealed class MatchFinalPreparationContext
    {
        public MatchBoardSharedContext Shared { get; set; }

        public Func<MissionPreparationStage> StageProvider { get; set; }

        public Func<bool> IsMissionPreparationCompleteProvider { get; set; }

        public ObservableCollection<LobbyPlayerItemViewModel> EligibleRoleParticipants { get; set; }
    }
}
