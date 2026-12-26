using Application.Ports;

namespace Application.Models
{
    /// <summary>Groups the ports required to evaluate account sessions and sanctions.</summary>
    public sealed class AccountAccessDependencyContext
    {
        public IAuthenticatedAccountSessionRegistry AccountSessionRegistry { get; init; }

        public IChatInfractionRepository ChatInfractionRepository { get; init; }

        public IUserRepository UserRepository { get; init; }

        public IAccountOperationLock AccountOperations { get; init; }

        public ISystemClock SystemClock { get; init; }
    }
}
