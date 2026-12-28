using System;
using System.Collections.Generic;
using System.Linq;
using System.ServiceModel;
using System.Text;
using System.Threading.Tasks;
using Services.DataContracts;
using Services.DataContracts.Friendship;

namespace Services.Contracts.Friendship
{
    /// <summary>
    /// Defines the friend request operations available to the account that owns the current session.
    /// </summary>
    [ServiceContract]
    public interface IFriendsRequestService
    {
        [OperationContract]
        Task<OperationResult> SendFriendRequestAsync(int senderUserId, string targetUserName);

        [OperationContract]
        Task<OperationResult> AcceptFriendRequestAsync(int receiverUserId, int senderUserId);

        [OperationContract]
        Task<OperationResult> RejectFriendRequestAsync(int receiverUserId, int senderUserId);

        [OperationContract]
        Task<OperationResult> CancelFriendRequestAsync(int senderUserId, int receiverUserId);

        [OperationContract]
        Task<List<FriendRequest>> GetPendingFriendRequestByUserIdAsync(int userId);

        [OperationContract]
        Task<List<FriendRequest>> GetSentFriendRequestByUserIdAsync(int userId);
    }
}
