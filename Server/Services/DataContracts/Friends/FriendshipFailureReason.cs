using System.Runtime.Serialization;

namespace Services.DataContracts
{
    /// <summary>Identifies controlled friendship and friend-request rejections published by WCF contracts.</summary>
    [DataContract]
    public enum FriendshipFailureReason
    {
        [EnumMember]
        None = 0,

        [EnumMember]
        ValidationFailed = 1,

        [EnumMember]
        UserNotFound = 2,

        [EnumMember]
        Duplicate = 3,

        [EnumMember]
        PlayerBlocked = 4,

        [EnumMember]
        InvalidState = 5,

        [EnumMember]
        PersistenceFailure = 6,

        [EnumMember]
        AccountSessionRequired = 7
    }
}
