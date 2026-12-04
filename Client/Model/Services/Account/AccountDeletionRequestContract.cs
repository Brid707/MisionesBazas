using System.Runtime.Serialization;

namespace Model.Services
{
    /// <summary>Preserves the server request schema without referencing the server assembly.</summary>
    [DataContract(Name = "AccountDeletionRequest", Namespace =
        "http://schemas.datacontract.org/2004/07/Services.DataContracts")]
    internal sealed class AccountDeletionRequestContract
    {
        [DataMember(Order = 1)]
        public string AccountSessionToken { get; set; }

        [DataMember(Order = 2)]
        public string CurrentPasswordHash { get; set; }
    }
}
