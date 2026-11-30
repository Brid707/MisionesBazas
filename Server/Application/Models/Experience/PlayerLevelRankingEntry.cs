namespace Application.Models
{
    /// <summary>Represents a player's persisted experience and level summary for leaderboard display.</summary>
    public sealed class PlayerLevelRankingEntry
    {
        public int IdUser { get; set; }

        public string Username { get; set; }

        public long TotalXp { get; set; }

        public int Level { get; set; }

        public long XpInLevel { get; set; }

        public long RemainingXp { get; set; }
    }
}
