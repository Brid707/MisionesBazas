using Application.Ports;

namespace Host
{
    internal sealed class AccountCredentialHostingContext
    {
        public IAccountAccessPolicy AccountAccess { get; set; }
        public IAccountCredentialChallengeStore Challenges { get; set; }
        public IDatabaseRecoveryMonitor DatabaseRecoveryMonitor { get; set; }
    }
}
