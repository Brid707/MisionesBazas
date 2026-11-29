using System;

namespace Model.Services
{
    /// <summary>
    /// Carries the identifier of a user removed from the active friends list.
    /// </summary>
    public sealed class FriendRemovedEventArgs : EventArgs
    {
        public FriendRemovedEventArgs(int removedByUserId)
        {
            RemovedByUserId = removedByUserId;
        }

        public int RemovedByUserId { get; }
    }
}
