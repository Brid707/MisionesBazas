using System;

namespace ViewModel.Models
{
    /// <summary>
    /// Groups friend request metadata passed to <see cref="ViewModels.FriendRequestItemViewModel"/>
    /// without exceeding three constructor parameters.
    /// </summary>
    public sealed class FriendRequestDetails
    {
        public int SenderUserId { get; set; }

        public string SenderUsername { get; set; }

        public int ReceiverUserId { get; set; }

        public string ReceiverUsername { get; set; }

        public DateTime RequestedAt { get; set; }
    }
}
