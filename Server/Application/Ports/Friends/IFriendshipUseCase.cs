using System.Collections.Generic;
using System.Threading.Tasks;
using Application.Models.Friendship;

namespace Application.Ports
{
    /// <summary>
    /// Defines the primary driving port for managing friendships, friend requests, and player blocks.
    /// </summary>
    public interface IFriendshipUseCase
    {
        List<FriendSummaryData> GetFriendsListByUserId(int userId);

        FriendshipActionOutcome BlockPlayer(int blockerUserId, int targetUserId);

        FriendshipActionOutcome UnblockPlayer(int blockerUserId, int targetUserId);

        FriendshipActionOutcome RemoveFriend(int userId, int friendUserId);

        Task<FriendshipActionOutcome> SendFriendRequestAsync(int senderUserId, string targetUsername);

        Task<FriendshipActionOutcome> AcceptFriendRequestAsync(int receiverUserId, int senderUserId);

        Task<FriendshipActionOutcome> RejectFriendRequestAsync(int receiverUserId, int senderUserId);

        Task<FriendshipActionOutcome> CancelFriendRequestAsync(int senderUserId, int receiverUserId);

        Task<List<FriendRequestData>> GetPendingFriendRequestsByUserIdAsync(int userId);

        Task<List<FriendRequestData>> GetSentFriendRequestsByUserIdAsync(int userId);

        bool CanSendGameInvitation(int senderUserId, int receiverUserId);
    }
}
