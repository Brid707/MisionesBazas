using Application.Ports;

namespace Application.Models
{
    public sealed class UserLoginDependencies
    {
        public IUserRepository UserRepository { get; set; }

        public IAccountCredentialRepository CredentialRepository { get; set; }

        public IAccountAccessPolicy AccountAccessPolicy { get; set; }

        public ISystemClock SystemClock { get; set; }
    }
}
