using System.Runtime.Serialization;

namespace Services.DataContracts
{
    /// <summary>Returns a stable failure reason when the server cannot issue a guest identity.</summary>
    [DataContract]
    public sealed class GuestSessionFault
    {
        [DataMember(Order = 1)]
        public GuestSessionFailureReason FailureReason { get; set; }
    }
}
