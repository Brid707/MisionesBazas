using Domain;

namespace Application.Models
{
    /// <summary>Associates a participant with the card skin that its room sees.</summary>
    public sealed class EquippedCardSkinData
    {
        public int ProfileOwnerUserId { get; set; }

        public CardSkin CardSkin { get; set; }
    }
}
