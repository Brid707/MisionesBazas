using System.Runtime.Serialization;

namespace Services.DataContracts
{
    /// <summary>Identifies controlled guest-session rejections without exposing internal capacity state.</summary>
    [DataContract]
    public enum GuestSessionFailureReason
    {
        [EnumMember]
        Unavailable = 0,

        [EnumMember]
        GuestCapacityReached = 1
    }
}
