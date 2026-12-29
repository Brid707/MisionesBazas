using System.Runtime.Serialization;

namespace Services.DataContracts
{
    /// <summary>Identifies controlled account registration and deactivation rejections published by WCF.</summary>
    [DataContract]
    public enum AccountOperationFailureReason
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
