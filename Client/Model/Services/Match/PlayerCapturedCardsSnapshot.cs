namespace Model.Services
{
    /// <summary>Describes the tricks and cards that a participant won.</summary>
    public sealed class PlayerCapturedCardsSnapshot
    {
        public int PlayerUserId { get; set; }

        public int WonTrickCount { get; set; }

        public int[] WonCardIds { get; set; }
    }
}
