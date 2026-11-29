namespace Services.Services
{
    /// <summary>
    /// Groups the recipient, target friend, and online status for a presence notification callback.
    /// </summary>
    internal sealed class FriendStatusNotification
    {
        public int TargetSubscriberUserId { get; set; }

        public int FriendUserId { get; set; }

        public bool IsOnline { get; set; }
    }
}
