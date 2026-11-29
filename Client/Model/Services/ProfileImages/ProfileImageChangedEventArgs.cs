using System;

namespace Model.Services
{
    /// <summary>
    /// Carries the owner identifier when a cached or remote profile image changes.
    /// </summary>
    public sealed class ProfileImageChangedEventArgs : EventArgs
    {
        public ProfileImageChangedEventArgs(int profileOwnerUserId)
        {
            ProfileOwnerUserId = profileOwnerUserId;
        }

        public int ProfileOwnerUserId { get; }
    }
}
