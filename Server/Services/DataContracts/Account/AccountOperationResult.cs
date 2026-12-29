using System.Runtime.Serialization;

namespace Services.DataContracts
{
    /// <summary>Represents the typed result contract for account management operations.</summary>
    [DataContract]
    public sealed class AccountOperationResult
    {
        [DataMember]
        public bool IsSuccess { get; set; }

        [DataMember]
        public AccountOperationFailureReason FailureReason { get; set; }
    }
}
