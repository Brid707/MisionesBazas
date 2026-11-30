namespace Domain
{
    /// <summary>
    /// Represents a player's computed level progression derived from accumulated experience points.
    /// </summary>
    public sealed record PlayerLevelProgress
    {
        public long TotalXp { get; init; }

        public int Level { get; init; }

        public long XpInLevel { get; init; }

        public long RemainingXp { get; init; }
    }
}
