using System;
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
        /// <summary>Gets the stored friends, or the last list read if storage is unavailable.</summary>
        /// <param name="userId">The account that owns the list.</param>
        /// <returns>The friends, or an empty list when none were read before the outage.</returns>
        List<FriendSummaryData> GetFriendsListByUserId(int userId);

        FriendshipActionOutcome BlockPlayer(int blockerUserId, int targetUserId);

        FriendshipActionOutcome UnblockPlayer(int blockerUserId, int targetUserId);

        FriendshipActionOutcome RemoveFriend(int userId, int friendUserId);

        Task<FriendshipActionOutcome> SendFriendRequestAsync(int senderUserId, string targetUsername);

        Task<FriendshipActionOutcome> AcceptFriendRequestAsync(int receiverUserId, int senderUserId);

        Task<FriendshipActionOutcome> RejectFriendRequestAsync(int receiverUserId, int senderUserId);

        Task<FriendshipActionOutcome> CancelFriendRequestAsync(int senderUserId, int receiverUserId);

        /// <summary>Gets the received requests, or the last ones read if storage is unavailable.</summary>
        /// <param name="userId">The account that received the requests.</param>
        /// <returns>The pending requests.</returns>
        /// <exception cref="InvalidOperationException">
        /// Thrown when storage is unavailable and no requests were read before the outage.
        /// </exception>
        Task<List<FriendRequestData>> GetPendingFriendRequestsByUserIdAsync(int userId);

        /// <summary>Gets the sent requests, or the last ones read if storage is unavailable.</summary>
        /// <param name="userId">The account that sent the requests.</param>
        /// <returns>The sent requests that are still pending.</returns>
        /// <exception cref="InvalidOperationException">
        /// Thrown when storage is unavailable and no requests were read before the outage.
        /// </exception>
        Task<List<FriendRequestData>> GetSentFriendRequestsByUserIdAsync(int userId);

        bool CanSendGameInvitation(int senderUserId, int receiverUserId);
    }
}
