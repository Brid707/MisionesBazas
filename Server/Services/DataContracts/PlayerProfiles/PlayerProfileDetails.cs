using System;
using System.Runtime.Serialization;

namespace Services.DataContracts
{
    /// <summary>Transports real own-account profile data; unavailable statistics remain null.</summary>
    [DataContract(Namespace = "http://schemas.datacontract.org/2004/07/PlayerProfiles")]
    public sealed class PlayerProfileDetails
    {
        [DataMember(Order = 1)]
        public string Username { get; set; }

        [DataMember(Order = 2)]
        public string Email { get; set; }

        [DataMember(Order = 3)]
        public DateTime AccountCreatedAtUtc { get; set; }

        [DataMember(Order = 4)]
        public string Biography { get; set; }

        [DataMember(Order = 5)]
        public long? TotalXp { get; set; }

        [DataMember(Order = 6)]
        public int? Level { get; set; }

        [DataMember(Order = 7)]
        public byte EquippedCardSkinId { get; set; }

        [DataMember(Order = 8)]
        public CardSkinUnlock[] CardSkins { get; set; }
    }
}
