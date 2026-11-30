using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows.Input;

using Model.PlayerProfileService;
using Model.Services;
using ViewModel.Base;

namespace ViewModel.ViewModels
{
    /// <summary>
    /// ViewModel for managing leaderboard ranking display and statistics.
    /// </summary>
    public sealed class ScoreBoardViewModel : ViewModelBase
    {
        private const int DefaultLeaderboardLimit = 20;

        private readonly IPlayerProfileClient _playerProfileClient;
        private bool _isBusy;

        /// <summary>
        /// Initializes a new instance of the <see cref="ScoreBoardViewModel"/> class.
        /// </summary>
        public ScoreBoardViewModel()
            : this(null)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="ScoreBoardViewModel"/> class with a profile service client.
        /// </summary>
        /// <param name="playerProfileClient">Client used to query experience rankings from the server.</param>
        public ScoreBoardViewModel(IPlayerProfileClient playerProfileClient)
        {
            _playerProfileClient = playerProfileClient;
            Rankings = new ObservableCollection<UserRankingItem>();
            LoadLeaderboardCommand = new AsyncRelayCommand(LoadLeaderboardAsync, CanLoadLeaderboard);
            CloseCommand = new RelayCommand(ExecuteClose);
        }

        /// <summary>
        /// Occurs when the scoreboard requests to close.
        /// </summary>
        public event EventHandler RequestClose;

        /// <summary>
        /// Gets the collection of ranked players to display in the leaderboard.
        /// </summary>
        public ObservableCollection<UserRankingItem> Rankings { get; }

        /// <summary>
        /// Gets the command that loads experience rankings from the server.
        /// </summary>
        public ICommand LoadLeaderboardCommand { get; }

        /// <summary>
        /// Gets the command that dismisses the scoreboard dialog.
        /// </summary>
        public ICommand CloseCommand { get; }

        /// <summary>
        /// Gets a value indicating whether the leaderboard request is currently running.
        /// </summary>
        public bool IsBusy
        {
            get => _isBusy;
            private set
            {
                SetProperty(ref _isBusy, value);
                CommandManager.InvalidateRequerySuggested();
            }
        }

        private bool CanLoadLeaderboard()
        {
            return !IsBusy && _playerProfileClient != null;
        }

        private async Task LoadLeaderboardAsync()
        {
            if (CanLoadLeaderboard())
            {
                IsBusy = true;
                try
                {
                    PlayerProfileClientResult result =
                        await _playerProfileClient.GetExperienceLeaderboardAsync(DefaultLeaderboardLimit);
                    ApplyLeaderboardResult(result);
                }
                finally
                {
                    IsBusy = false;
                }
            }
        }

        private void ApplyLeaderboardResult(PlayerProfileClientResult result)
        {
            if (result != null && result.IsSuccessful && result.LeaderboardEntries != null)
            {
                Rankings.Clear();
                foreach (PlayerLeaderboardEntry entry in result.LeaderboardEntries)
                {
                    Rankings.Add(new UserRankingItem
                    {
                        Position = entry.Position,
                        Username = entry.Username,
                        TotalXP = entry.TotalXP,
                        Level = entry.Level
                    });
                }
            }
        }

        private void ExecuteClose()
        {
            RequestClose?.Invoke(this, EventArgs.Empty);
        }
    }
}
