using Application.Ports;
using Application.UseCases;

namespace Application.Models
{
    /// <summary>Groups lifecycle ports without depending on WCF, EF or filesystem implementations.</summary>
    public sealed class AccountDeletionDependencyContext
    {
        public IAccountAccessPolicy AccountAccess { get; set; }

        public IAccountCredentialChallengeStore Challenges { get; set; }

        public IAccountDeletionRepository Repository { get; set; }

        public IAccountParticipationGuard Participation { get; set; }

        public IAccountDeletionPublisher Publisher { get; set; }

        public IProfileImageStorage ProfileImages { get; set; }

        public LastKnownAccountDataRegistry LastKnownAccountData { get; set; }
    }
}
