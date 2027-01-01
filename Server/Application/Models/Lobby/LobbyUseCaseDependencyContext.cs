using Application.Ports;

namespace Application.Models
{
    /// <summary>Groups the ports required to orchestrate lobby rooms and match transitions.</summary>
    public sealed class LobbyUseCaseDependencyContext
    {
        public IAccountOperationLock AccountOperations { get; init; }

        public IAuthenticatedAccountSessionRegistry AccountSessions { get; init; }

        public ILobbyHostSelection LobbyHostSelection { get; init; }

        public IMatchUseCase MatchUseCase { get; init; }

        public ILobbyCodeGenerator LobbyCodeGenerator { get; init; }

        public IIdentifierGenerator IdentifierGenerator { get; init; }
    }
}
