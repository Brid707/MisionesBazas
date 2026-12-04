using Application.Ports;

namespace Application.Models
{
    public sealed class AccountAccessDependencies
    {
        public IAuthenticatedAccountSessionRegistry AccountSessionRegistry { get; set; }

        public IChatInfractionRepository ChatInfractionRepository { get; set; }

        public IUserRepository UserRepository { get; set; }

        public IAccountOperationLock AccountOperations { get; set; }

        public ISystemClock SystemClock { get; set; }
    }
}
