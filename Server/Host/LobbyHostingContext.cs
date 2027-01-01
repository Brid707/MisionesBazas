using Application.Ports;
using Services.Security;
using Services.Services;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Host
{
    /// <summary>Groups existing lobby hosting collaborators without a four-parameter factory.</summary>
    internal sealed class LobbyHostingContext
    {
        public IAccountOperationLock AccountOperations { get; set; }

        public IAccountParticipationGuard Participation { get; set; }

        public IAuthenticatedAccountSessionRegistry AccountSessions { get; set; }

        public IExperienceRepository ExperienceRepository { get; set; }

        public ILobbyChatMessageUseCase ChatMessageUseCase { get; set; }

        public IAccountAccessPolicy AccountAccessPolicy { get; set; }

        public IGuestParticipantCredentialRegistry GuestCredentialRegistry { get; set; }

        public ILobbyConnectionRegistry ConnectionRegistry { get; set; }

        public IMatchClock MatchClock { get; set; }

        public ILoggerFactory LoggerFactory { get; set; }
    }
}
