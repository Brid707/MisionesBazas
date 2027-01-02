using System;

namespace Model.Services
{
    /// <summary>Describes the private profile of the signed-in account.</summary>
    public sealed class PlayerProfileDetails
    {
        public string Username { get; set; }

        public string Email { get; set; }

        public DateTime AccountCreatedAtUtc { get; set; }

        public string Biography { get; set; }

        public long? TotalXp { get; set; }

        public int? Level { get; set; }

        public byte EquippedCardSkinId { get; set; }

        public CardSkinUnlock[] CardSkins { get; set; }
    }
}
