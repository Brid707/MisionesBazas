namespace Model.Services
{
    /// <summary>Describes the level that a card skin requires.</summary>
    public sealed class CardSkinUnlock
    {
        public byte CardSkinId { get; set; }

        public int RequiredLevel { get; set; }
    }
}
