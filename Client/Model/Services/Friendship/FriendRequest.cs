using System;

namespace Model.Services
{
    /// <summary>Describes a friend request exchanged between two players.</summary>
    public sealed class FriendRequest
    {
        public int SenderUserId { get; set; }

        public string SenderUsername { get; set; }

        public int ReceiverUserId { get; set; }

        public string ReceiverUsername { get; set; }

        public DateTime RequestedAt { get; set; }
    }
}
