using System.Runtime.Serialization;

namespace Services.DataContracts
{
    /// <summary>Represents the typed result contract for friendship and friend-request operations.</summary>
    [DataContract]
    public sealed class FriendshipOperationResult
    {
        [DataMember]
        public bool IsSuccess { get; set; }

        [DataMember]
        public FriendshipFailureReason FailureReason { get; set; }
    }
}
