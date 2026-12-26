using Application.Ports;

namespace Application.Models
{
    /// <summary>Groups the persistence and clock ports required by account management workflows.</summary>
    public sealed class AccountManagementDependencyContext
    {
        public IUserRepository UserRepository { get; init; }

        public IBlockedAccountEmailRepository BlockedAccountEmailRepository { get; init; }

        public ISystemClock SystemClock { get; init; }
    }
}
