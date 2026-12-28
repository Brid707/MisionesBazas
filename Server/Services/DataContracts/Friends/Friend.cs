using System.Runtime.Serialization;

namespace Services.DataContracts.Friendship
{
    /// <summary>Describes a friend of the requesting account and whether that friend is connected.</summary>
    [DataContract]
    public sealed class Friend
    {
        [DataMember]
        public int UserId { get; set; }

        [DataMember]
        public string Username { get; set; }

        [DataMember]
        public bool IsOnline { get; set; }
    }
}
