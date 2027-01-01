using Application.Ports;
using Application.UseCases;
using Services.Services;

namespace Host
{
    /// <summary>Groups the collaborators that the social services share with the rest of the server.</summary>
    internal sealed class SocialHostingContext
    {
        public IUserRepository UserRepository { get; set; }

        public IAccountAccessPolicy AccountAccessPolicy { get; set; }

        public IFriendshipNotificationDispatcher NotificationDispatcher { get; set; }

        public IDatabaseRecoveryMonitor DatabaseRecoveryMonitor { get; set; }

        public LastKnownAccountDataRegistry LastKnownAccountData { get; set; }
    }
}
