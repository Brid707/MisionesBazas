using System.Runtime.Serialization;

namespace Services.DataContracts
{
    /// <summary>Exposes public reconnection grace state while a match pauses for missing players.</summary>
    [DataContract(Namespace = "http://schemas.datacontract.org/2004/07/Gameplay")]
    public sealed class MatchReconnectionSnapshot
    {
        [DataMember(Order = 1)]
        public bool IsWaitingForReconnection { get; set; }

        [DataMember(Order = 2)]
        public int[] DisconnectedUserIds { get; set; }

        [DataMember(Order = 3)]
        public int RemainingGraceSeconds { get; set; }
    }
}
