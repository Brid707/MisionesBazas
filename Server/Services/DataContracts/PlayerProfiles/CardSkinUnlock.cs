using System.Runtime.Serialization;

namespace Services.DataContracts
{
    /// <summary>Transports the level that a card skin requires.</summary>
    [DataContract(Namespace = "http://schemas.datacontract.org/2004/07/PlayerProfiles")]
    public sealed class CardSkinUnlock
    {
        [DataMember(Order = 1)]
        public byte CardSkinId { get; set; }

        [DataMember(Order = 2)]
        public int RequiredLevel { get; set; }
    }
}
