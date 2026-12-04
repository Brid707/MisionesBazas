using System.Runtime.Serialization;

namespace Model.Services
{
    /// <summary>
    /// Mirrors the closed wire enumeration; presentation-only states stay outside the transport contract.
    /// </summary>
    [DataContract(Name = "AccountDeletionStatus", Namespace =
        "http://schemas.datacontract.org/2004/07/Services.DataContracts")]
    internal enum AccountDeletionStatusContract
    {
        [EnumMember]
        Unavailable = 0,
        [EnumMember]
        Deleted = 1,
        [EnumMember]
        AuthenticationRequired = 2,
        [EnumMember]
        InvalidPassword = 3,
        [EnumMember]
        ActiveParticipation = 4,
        [EnumMember]
        InvalidRequest = 5,
        [EnumMember]
        ResultUnconfirmed = 6
    }
}
