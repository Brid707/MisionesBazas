namespace ViewModel.ViewModels
{
    /// <summary>
    /// Represents a single player entry in the leaderboard ranking.
    /// </summary>
    public sealed class UserRankingItem
    {
        public ProfileImageViewModel ProfileImage { get; set; }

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
        public long TotalXP { get; set; }

        /// <summary>
        /// Gets or sets the player level computed from total experience points.
        /// </summary>
        public int Level { get; set; }
    }
}
