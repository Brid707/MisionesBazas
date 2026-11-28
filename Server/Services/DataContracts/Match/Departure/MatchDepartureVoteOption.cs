using System.Runtime.Serialization;

namespace Services.DataContracts
{
    /// <summary>Identifies the WCF-serialized vote option after a participant leaves a 4-player match.</summary>
    [DataContract(Namespace = "http://schemas.datacontract.org/2004/07/Gameplay")]
    public enum MatchDepartureVoteOption
    {
        [EnumMember]
        None = 0,

        [EnumMember]
        RestartMissionWithThreePlayers = 1,

        [EnumMember]
        ReturnToLobby = 2
    }
}
