namespace ViewModel.ViewModels
{
    /// <summary>
    /// Represents a single player entry in the leaderboard ranking.
    /// </summary>
    public sealed class UserRankingItem
    {
        public ProfileImageViewModel ProfileImage { get; set; }

        public int Position { get; set; }

        public string Username { get; set; }

        public long TotalXP { get; set; }

        public int Level { get; set; }
    }
}
