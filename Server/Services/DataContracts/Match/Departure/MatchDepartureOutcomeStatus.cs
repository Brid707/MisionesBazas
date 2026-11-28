using System.Runtime.Serialization;

namespace Services.DataContracts
{
    /// <summary>Describes the WCF-serialized resolution status of a match departure or vote.</summary>
    [DataContract(Namespace = "http://schemas.datacontract.org/2004/07/Gameplay")]
    public enum MatchDepartureOutcomeStatus
    {
        [EnumMember]
        None = 0,

        [EnumMember]
        VotingResolution = 1,

        [EnumMember]
        ReturnedToLobby = 2,

        [EnumMember]
        RestartedWithThreePlayers = 3,

        [EnumMember]
        TerminatedMatchExit = 4
    }
}
