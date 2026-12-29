using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Model.IFriendsRequestService;

namespace Model.Services
{
    /// <summary>
    /// Abstraction of the client-side channel for sending, accepting, rejecting, and querying friend requests.
    /// </summary>
    public interface IFriendsRequestClient : IDisposable
    {
        event EventHandler<ConnectionErrorEventArgs> ConnectionErrorOccurred;

        Task<IList<FriendRequest>> GetPendingFriendRequestByUserIdAsync(int userId);

        Task<IList<FriendRequest>> GetSentFriendRequestByUserIdAsync(int userId);

        Task<FriendshipOperationResult> SendFriendRequestAsync(int senderUserId, string targetUserName);

        Task<FriendshipOperationResult> AcceptFriendRequestAsync(int receiverUserId, int senderUserId);

        Task<FriendshipOperationResult> RejectFriendRequestAsync(int receiverUserId, int senderUserId);

        Task<FriendshipOperationResult> CancelFriendRequestAsync(int senderUserId, int receiverUserId);
    }
}
