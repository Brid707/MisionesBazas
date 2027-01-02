namespace Model.Services
{
    /// <summary>Describes the card skin that a room participant shows.</summary>
    public sealed class EquippedCardSkin
    {
        public int ProfileOwnerUserId { get; set; }

        public byte CardSkinId { get; set; }
    }
}
