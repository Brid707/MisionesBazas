using System.Runtime.Serialization;

namespace Model.Services
{
    [DataContract(Name = "AccountOperationResult",
        Namespace = "http://schemas.datacontract.org/2004/07/Services.DataContracts")]
    internal sealed class OperationResultContract
    {
        [DataMember]
        public bool IsSuccess { get; set; }

        [DataMember]
        public AccountOperationFailureReasonContract FailureReason { get; set; }
    }
}
