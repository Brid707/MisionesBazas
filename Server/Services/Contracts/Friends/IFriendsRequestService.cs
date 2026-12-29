using System.Collections.Generic;
using System.ServiceModel;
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
        Task<FriendshipOperationResult> SendFriendRequestAsync(int senderUserId, string targetUserName);

        [OperationContract]
        Task<FriendshipOperationResult> AcceptFriendRequestAsync(int receiverUserId, int senderUserId);

        [OperationContract]
        Task<FriendshipOperationResult> RejectFriendRequestAsync(int receiverUserId, int senderUserId);

        [OperationContract]
        Task<FriendshipOperationResult> CancelFriendRequestAsync(int senderUserId, int receiverUserId);

        [OperationContract]
        Task<List<FriendRequest>> GetPendingFriendRequestByUserIdAsync(int userId);

        [OperationContract]
        Task<List<FriendRequest>> GetSentFriendRequestByUserIdAsync(int userId);
    }
}
