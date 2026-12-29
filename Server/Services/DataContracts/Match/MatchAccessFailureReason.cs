using System.Runtime.Serialization;

namespace Services.DataContracts
{
    /// <summary>Identifies controlled match access and execution failures returned in MatchAccessFault.</summary>
    [DataContract(Namespace = "http://schemas.datacontract.org/2004/07/Gameplay")]
    public enum MatchAccessFailureReason
    {
        [EnumMember]
        OperationUnavailable = 0,

        [EnumMember]
        MatchUnavailable = 1,

        [EnumMember]
        ParticipantNotAllowed = 2,

        [EnumMember]
        InvalidSubmission = 3,

        [EnumMember]
        LobbyHostRequired = 4,

        [EnumMember]
        MatchStartRejected = 5,

        [EnumMember]
        RequestLimitReached = 6,

        [EnumMember]
        MissionEvaluationUnavailable = 7,

        [EnumMember]
        MissionRetryPreparationUnavailable = 8
    }
}
