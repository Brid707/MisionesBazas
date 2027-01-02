using System.Runtime.Serialization;

namespace Services.DataContracts
{
    /// <summary>Transports the card skin that a room participant shows.</summary>
    [DataContract(Namespace = "http://schemas.datacontract.org/2004/07/PlayerProfiles")]
    public sealed class EquippedCardSkin
    {
        [DataMember(Order = 1)]
        public int ProfileOwnerUserId { get; set; }

        [DataMember(Order = 2)]
        public byte CardSkinId { get; set; }
    }
}
