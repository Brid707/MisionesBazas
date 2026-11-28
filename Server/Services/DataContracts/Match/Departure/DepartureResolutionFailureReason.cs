using System.Runtime.Serialization;

namespace Services.DataContracts
{
    /// <summary>Identifies business rejection reasons for a post-departure vote submission.</summary>
    [DataContract(Namespace = "http://schemas.datacontract.org/2004/07/Gameplay")]
    public enum DepartureResolutionFailureReason
    {
        [EnumMember]
        None = 0,

        [EnumMember]
        InvalidSubmission = 1,

        [EnumMember]
        MatchUnavailable = 2,

        [EnumMember]
        ParticipantNotAllowed = 3,

        [EnumMember]
        WrongMissionAttempt = 4,

        [EnumMember]
        VotingNotActive = 5,

        [EnumMember]
        AlreadyVoted = 6,

        [EnumMember]
        StaleMatchState = 7,

        [EnumMember]
        OperationUnavailable = 8
    }
}
