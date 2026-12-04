using System.Runtime.Serialization;

namespace Services.DataContracts
{
    /// <summary>
    /// Publishes stable account-deletion results without exposing persistence or transport diagnostics.
    /// </summary>
    [DataContract]
    public enum AccountDeletionStatus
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
