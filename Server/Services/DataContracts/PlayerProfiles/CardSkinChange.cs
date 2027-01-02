using System.Runtime.Serialization;

namespace Services.DataContracts
{
    /// <summary>Equips a card skin on the authenticated account; no target account ID is accepted.</summary>
    [DataContract(Namespace = "http://schemas.datacontract.org/2004/07/PlayerProfiles")]
    public sealed class CardSkinChange
    {
        [DataMember(Order = 1)]
        public string AccountSessionToken { get; set; }

        [DataMember(Order = 2)]
        public byte CardSkinId { get; set; }
    }
}
