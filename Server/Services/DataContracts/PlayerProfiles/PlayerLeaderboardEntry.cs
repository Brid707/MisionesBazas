using System.Runtime.Serialization;

namespace Services.DataContracts
{
    /// <summary>Transports a ranked player's accumulated experience and computed level.</summary>
    [DataContract(Namespace = "http://schemas.datacontract.org/2004/07/PlayerProfiles")]
    public sealed class PlayerLeaderboardEntry
    {
        [DataMember(Order = 7)]
        public int ProfileOwnerUserId { get; set; }

        [DataMember(Order = 1)]
        public int Position { get; set; }

        [DataMember(Order = 2)]
        public string Username { get; set; }

        [DataMember(Order = 3)]
        public long TotalXP { get; set; }

        [DataMember(Order = 4)]
        public int Level { get; set; }

        [DataMember(Order = 5)]
        public long XpInLevel { get; set; }

        [DataMember(Order = 6)]
        public long RemainingXp { get; set; }
    }
}
