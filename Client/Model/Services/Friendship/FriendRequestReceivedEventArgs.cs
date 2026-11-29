using System;
using Model.IFriendShipService;

namespace Model.Services
{
    /// <summary>
    /// Carries an incoming friend request pushed from the friendship service.
    /// </summary>
    public sealed class FriendRequestReceivedEventArgs : EventArgs
    {
        public FriendRequestReceivedEventArgs(FriendRequest friendRequest)
        {
            FriendRequest = friendRequest;
        }

        public FriendRequest FriendRequest { get; }
    }
}
