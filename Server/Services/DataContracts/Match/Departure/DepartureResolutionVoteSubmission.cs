using System;
using System.Runtime.Serialization;

namespace Services.DataContracts
{
    /// <summary>Carries a remaining player's vote to continue with three players or return to the lobby.</summary>
    [DataContract(Namespace = "http://schemas.datacontract.org/2004/07/Gameplay")]
    public sealed class DepartureResolutionVoteSubmission
    {
        [DataMember(Order = 1)]
        public string LobbyCode { get; set; }

        [DataMember(Order = 2)]
        public Guid MatchId { get; set; }

        [DataMember(Order = 3)]
        public int MissionAttemptId { get; set; }

        [DataMember(Order = 4)]
        public long ExpectedMatchStateVersion { get; set; }

        [DataMember(Order = 5)]
        public MatchDepartureVoteOption SelectedOption { get; set; }
    }
}
