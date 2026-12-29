using System.Runtime.Serialization;

namespace Services.DataContracts
{
    /// <summary>
    /// Publishes closed account-credential outcomes without exposing persistence or transport details.
    /// </summary>
    [DataContract]
    public enum AccountCredentialStatus
    {
        [EnumMember]
        Unavailable = 0,

        [EnumMember]
        ChallengeIssued = 1,

        [EnumMember]
        CodeConfirmed = 2,

        [EnumMember]
        EmailVerified = 3,

        [EnumMember]
        PasswordUpdated = 4,

        [EnumMember]
        InvalidInput = 5,

        [EnumMember]
        AccountUnavailable = 6,

        [EnumMember]
        RetryLater = 7,

        [EnumMember]
        InvalidCode = 8,

        [EnumMember]
        CodeExpired = 9,

        [EnumMember]
        AttemptsExceeded = 10,

        [EnumMember]
        CodeUnavailable = 11,

        [EnumMember]
        NotAllowed = 12,

        [EnumMember]
        PasswordUpdateUnconfirmed = 13
    }
}
