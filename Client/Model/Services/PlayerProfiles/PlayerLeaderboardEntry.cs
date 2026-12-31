namespace Model.Services
{
    /// <summary>Describes one ranked player of the experience leaderboard.</summary>
    public sealed class PlayerLeaderboardEntry
    {
        public int ProfileOwnerUserId { get; set; }

        public int Position { get; set; }

        public string Username { get; set; }

        public long TotalXP { get; set; }

        public int Level { get; set; }
    }
}
