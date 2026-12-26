using System;

namespace Application.Models.Friendship
{
    /// <summary>Represents a pending or sent friend request within the application boundary.</summary>
    public sealed class FriendRequestData
    {
        public int SenderIdUser { get; set; }

        public string SenderUsername { get; set; }

        public int ReceiverIdUser { get; set; }

        public string ReceiverUsername { get; set; }

        public byte Status { get; set; }

        public DateTime RequestDate { get; set; }
    }
}
