using System.Runtime.Serialization;

namespace Services.DataContracts
{
    /// <summary>Identifies controlled lobby operation rejections published by the WCF contract.</summary>
    [DataContract]
    public enum LobbyFailureReason
    {
        [EnumMember]
        None = 0,

        [EnumMember]
        ValidationFailed = 1,

        [EnumMember]
        UserNotFound = 2,

        [EnumMember]
        LobbyNotFound = 3,

        [EnumMember]
        LobbyFull = 4,

        [EnumMember]
        LobbyInProgress = 5,

        [EnumMember]
        HostRequired = 6,

        [EnumMember]
        KickedParticipantReentryDenied = 7,

        [EnumMember]
        PersistenceFailure = 8
    }
}
