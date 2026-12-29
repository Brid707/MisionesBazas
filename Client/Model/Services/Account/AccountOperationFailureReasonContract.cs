using System.Runtime.Serialization;

namespace Model.Services
{
    /// <summary>Mirrors the closed wire enumeration for account management rejections.</summary>
    [DataContract(Name = "AccountOperationFailureReason",
        Namespace = "http://schemas.datacontract.org/2004/07/Services.DataContracts")]
    internal enum AccountOperationFailureReasonContract
    {
        [EnumMember]
        None = 0,

        [EnumMember]
        ValidationFailed = 1,

        [EnumMember]
        EmailAlreadyRegistered = 2,

        [EnumMember]
        UsernameAlreadyRegistered = 3,

        [EnumMember]
        EmailPermanentlyBlocked = 4,

        [EnumMember]
        PersistenceFailure = 5,

        [EnumMember]
        AccountCredentialClientRequired = 6
    }
}
