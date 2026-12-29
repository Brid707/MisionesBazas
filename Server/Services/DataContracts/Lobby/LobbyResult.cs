using System.Runtime.Serialization;

namespace Services.DataContracts
{
    /// <summary>
    /// Represents the specialized result contract for lobby room operations.
    /// </summary>
    [DataContract]
    public sealed class LobbyResult
    {
        [DataMember]
        public bool IsSuccess { get; set; }

        [DataMember]
        public LobbyFailureReason FailureReason { get; set; }

        [DataMember]
        public string GuestSessionToken { get; set; }

        [DataMember]
        public int GuestUserId { get; set; }

        [DataMember]
        public Lobby Lobby { get; set; }
    }
}
