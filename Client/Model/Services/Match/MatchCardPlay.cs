namespace Model.Services
{
    /// <summary>Describes a card played in a trick.</summary>
    public sealed class MatchCardPlay
    {
        public int PlayerUserId { get; set; }

        public int CardId { get; set; }
    }
}
