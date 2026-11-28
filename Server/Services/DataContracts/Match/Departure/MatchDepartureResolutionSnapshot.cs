using System.Runtime.Serialization;

namespace Services.DataContracts
{
    /// <summary>Exposes public voting progress while a 4-player match resolves a player's departure.</summary>
    [DataContract(Namespace = "http://schemas.datacontract.org/2004/07/Gameplay")]
    public sealed class MatchDepartureResolutionSnapshot
    {
        [DataMember(Order = 1)]
        public bool IsVotingActive { get; set; }

        [DataMember(Order = 2)]
        public int DepartedUserId { get; set; }

        [DataMember(Order = 3)]
        public int RemainingParticipantsCount { get; set; }

        [DataMember(Order = 4)]
        public int[] VotedUserIds { get; set; }

        [DataMember(Order = 5)]
        public int RestartVotesCount { get; set; }

        [DataMember(Order = 6)]
        public int ReturnToLobbyVotesCount { get; set; }
    }
}
