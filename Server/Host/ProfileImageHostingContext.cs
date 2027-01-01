using Application.Ports;
using Application.UseCases;

namespace Host
{
    /// <summary>Groups the collaborators that the image service shares with the rest of the server.</summary>
    internal sealed class ProfileImageHostingContext
    {
        public IAccountAccessPolicy AccountAccessPolicy { get; set; }

        public IDatabaseRecoveryMonitor DatabaseRecoveryMonitor { get; set; }

        public LastKnownAccountDataRegistry LastKnownAccountData { get; set; }
    }
}
