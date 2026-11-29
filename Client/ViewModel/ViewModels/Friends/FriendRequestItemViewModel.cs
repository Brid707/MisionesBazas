using System;
using ViewModel.Base;
using ViewModel.Models;

namespace ViewModel.ViewModels
{
    /// <summary>
    /// Presentation model representing a pending incoming or outgoing friend request row.
    /// </summary>
    public sealed class FriendRequestItemViewModel : ViewModelBase
    {
        public FriendRequestItemViewModel(FriendRequestDetails requestDetails)
        {
            if (requestDetails == null)
            {
                throw new ArgumentNullException(nameof(requestDetails));
            }

            SenderUserId = requestDetails.SenderUserId;
            SenderUsername = requestDetails.SenderUsername ?? string.Empty;
            ReceiverUserId = requestDetails.ReceiverUserId;
            ReceiverUsername = requestDetails.ReceiverUsername ?? string.Empty;
            RequestedAt = requestDetails.RequestedAt;
        }

        public int SenderUserId { get; }

        public string SenderUsername { get; }

        public int ReceiverUserId { get; }

        public string ReceiverUsername { get; }

        public DateTime RequestedAt { get; }
    }
}
