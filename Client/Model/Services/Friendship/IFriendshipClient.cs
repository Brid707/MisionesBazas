using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Model.IFriendShipService;

namespace Model.Services
{
    /// <summary>
    /// Abstraction of the client-side duplex friendship channel for social operations and real-time events.
    /// </summary>
    public interface IFriendshipClient : IDisposable
    {
        event EventHandler<FriendRequestReceivedEventArgs> FriendRequestReceived;

        event EventHandler<FriendStatusChangedEventArgs> FriendStatusChanged;

        event EventHandler<FriendRemovedEventArgs> FriendRemoved;

        event EventHandler<GameInvitationReceivedEventArgs> GameInvitationReceived;

        event EventHandler<ConnectionErrorEventArgs> ConnectionErrorOccurred;

        Task SubscribeSocialEventsAsync(int userId);

        Task UnsubscribeSocialEventsAsync(int userId);

        Task<IList<Friend>> GetFriendsListByUserIdAsync(int userId);

        Task<FriendshipOperationResult> RemoveFriendAsync(int userId, int friendUserId);

        Task<FriendshipOperationResult> BlockPlayerAsync(int blockerUserId, int targetUserId);

        Task<FriendshipOperationResult> UnblockPlayerAsync(int blockerUserId, int targetUserId);

        Task<bool> IsGameInvitationSentAsync(GameInvitation gameInvitation);
    }
}
