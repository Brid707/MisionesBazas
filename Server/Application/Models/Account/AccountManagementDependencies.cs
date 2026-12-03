using Application.Ports;

namespace Application.Models
{
    public sealed class AccountManagementDependencies
    {
        public IUserRepository UserRepository { get; set; }

        public IBlockedAccountEmailRepository BlockedAccountEmailRepository { get; set; }

        public ISystemClock SystemClock { get; set; }
    }
}
