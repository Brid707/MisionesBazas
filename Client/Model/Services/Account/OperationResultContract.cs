using System.Runtime.Serialization;

namespace Model.Services
{
    [DataContract(Name = "OperationResult",
        Namespace = "http://schemas.datacontract.org/2004/07/Services.DataContracts")]
    internal class OperationResultContract
    {
        [DataMember]
        public bool IsSuccess { get; set; }

        [DataMember]
        public string Message { get; set; }

        [DataMember]
        public int ErrorCode { get; set; }
    }
}
