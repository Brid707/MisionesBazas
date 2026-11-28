using System.Runtime.Serialization;

namespace Services.DataContracts
{
    /// <summary>Transfers post-departure voting validation rejections over the match channel.</summary>
    [DataContract(Namespace = "http://schemas.datacontract.org/2004/07/Gameplay")]
    public sealed class DepartureResolutionFault
    {
        [DataMember(Order = 1)]
        public DepartureResolutionFailureReason FailureReason { get; set; }
    }
}
