namespace Application.Models.Friendship
{
    /// <summary>Represents an accepted friend entry and online presence summary in the application layer.</summary>
    public sealed class FriendSummaryData
    {
        public int IdUser { get; set; }

        public string Username { get; set; }

        public bool IsOnline { get; set; }
    }
}
