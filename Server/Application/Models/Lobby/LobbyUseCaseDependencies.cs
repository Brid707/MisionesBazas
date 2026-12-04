using Application.Ports;

namespace Application.Models
{
    public sealed class LobbyUseCaseDependencies
    {
        public IAccountOperationLock AccountOperations { get; set; }

        public IUserRepository UserRepository { get; set; }

        public ILobbyHostSelection LobbyHostSelection { get; set; }

        public IMatchUseCase MatchUseCase { get; set; }

        public ILobbyCodeGenerator LobbyCodeGenerator { get; set; }
    }
}
