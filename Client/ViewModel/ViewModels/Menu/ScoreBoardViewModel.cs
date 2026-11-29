using System;
using System.Collections.ObjectModel;
using System.Windows.Input;
using ViewModel.Base;

namespace ViewModel.ViewModels
{
    /// <summary>
    /// Represents a single player entry in the leaderboard ranking.
    /// </summary>
    public sealed class UserRankingItem
    {
        /// <summary>
        /// Gets or sets the ranking position.
        /// </summary>
        public int Position { get; set; }

        /// <summary>
        /// Gets or sets the display username of the player.
        /// </summary>
        public string Username { get; set; }

        /// <summary>
        /// Gets or sets the total accumulated experience points.
        /// </summary>
        public int TotalXP { get; set; }
    }

    /// <summary>
    /// ViewModel for managing leaderboard ranking display and statistics.
    /// </summary>
    public sealed class ScoreBoardViewModel : ViewModelBase
    {
        private const int FirstPlacePosition = 1;
        private const int SecondPlacePosition = 2;
        private const int ThirdPlacePosition = 3;
        private const string FirstPlaceSampleUsername = "ChampionPlayer";
        private const string SecondPlaceSampleUsername = "AceCardMaster";
        private const string ThirdPlaceSampleUsername = "TrickWinner";
        private const int FirstPlaceSampleXp = 5200;
        private const int SecondPlaceSampleXp = 4350;
        private const int ThirdPlaceSampleXp = 3100;

        /// <summary>
        /// Occurs when the scoreboard requests to close.
        /// </summary>
        public event Action RequestClose;

        /// <summary>
        /// Initializes a new instance of the <see cref="ScoreBoardViewModel"/> class.
        /// </summary>
        public ScoreBoardViewModel()
        {
            Rankings = new ObservableCollection<UserRankingItem>();

            CloseCommand = new RelayCommand(ExecuteClose);

            LoadSampleRankings();
        }

        /// <summary>
        /// Gets the collection of ranked players to display in the leaderboard.
        /// </summary>
        public ObservableCollection<UserRankingItem> Rankings { get; }

        /// <summary>
        /// Gets the command that dismisses the scoreboard dialog.
        /// </summary>
        public ICommand CloseCommand { get; }

        private void LoadSampleRankings()
        {
            // TODO: Retrieve global user rankings from backend service.
            Rankings.Add(new UserRankingItem
            {
                Position = FirstPlacePosition,
                Username = FirstPlaceSampleUsername,
                TotalXP = FirstPlaceSampleXp
            });
            Rankings.Add(new UserRankingItem
            {
                Position = SecondPlacePosition,
                Username = SecondPlaceSampleUsername,
                TotalXP = SecondPlaceSampleXp
            });
            Rankings.Add(new UserRankingItem
            {
                Position = ThirdPlacePosition,
                Username = ThirdPlaceSampleUsername,
                TotalXP = ThirdPlaceSampleXp
            });
        }

        private void ExecuteClose()
        {
            RequestClose?.Invoke();
        }
    }
}
