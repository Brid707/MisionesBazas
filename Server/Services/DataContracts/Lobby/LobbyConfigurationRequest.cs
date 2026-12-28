using System.Runtime.Serialization;

namespace Services.DataContracts
{
    /// <summary>
    /// Represents the configuration settings specified when creating or updating a lobby room.
    /// </summary>
    [DataContract(Name = "LobbySettings")]
    public sealed class LobbyConfigurationRequest
    {
        [DataMember]
        public byte TargetMissionCount { get; set; }

        [DataMember]
        public byte PlayerLimit { get; set; }

        [DataMember]
        public bool IsPrivate { get; set; } = true;
    }
}
