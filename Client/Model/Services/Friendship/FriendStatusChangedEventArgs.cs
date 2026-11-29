using System;

namespace Model.Services
{
    /// <summary>
    /// Carries online presence updates for a friend participant.
    /// </summary>
    public sealed class FriendStatusChangedEventArgs : EventArgs
    {
        public FriendStatusChangedEventArgs(int friendUserId, bool isOnline)
        {
            FriendUserId = friendUserId;
            IsOnline = isOnline;
        }

        public int FriendUserId { get; }

        public bool IsOnline { get; }
    }
}
