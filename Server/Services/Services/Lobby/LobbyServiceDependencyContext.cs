using Application.Ports;
using Services.Security;

namespace Services.Services
{
    /// <summary>Groups the collaborators that every lobby service instance shares.</summary>
    public sealed class LobbyServiceDependencyContext
    {
        public ILobbyUseCase LobbyUseCase { get; set; }

        public ILobbyChatMessageUseCase ChatMessageUseCase { get; set; }

        public IAccountAccessPolicy AccountAccessPolicy { get; set; }

        public IGuestParticipantCredentialRegistry GuestCredentialRegistry { get; set; }

        public ILobbyConnectionRegistry ConnectionRegistry { get; set; }

        public IMatchClock MatchClock { get; set; }
    }
}
