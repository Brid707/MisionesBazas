using Application.Ports;
using Application.UseCases;
using Services.Security;
using Services.Services;

namespace Host
{
    /// <summary>Groups the collaborators that the profile service shares with the rest of the server.</summary>
    internal sealed class PlayerProfileHostingContext
    {
        public IAccountAccessPolicy AccountAccessPolicy { get; set; }

        public IAccountOperationLock AccountOperations { get; set; }

        public IAccountParticipationGuard Participation { get; set; }

        public IExperienceRepository ExperienceRepository { get; set; }

        public IGuestParticipantCredentialRegistry GuestCredentialRegistry { get; set; }

        public ILobbyCallbackRegistry CallbackRegistry { get; set; }

        public IDatabaseRecoveryMonitor DatabaseRecoveryMonitor { get; set; }

        public LastKnownAccountDataRegistry LastKnownAccountData { get; set; }
    }
}
