using Application.Ports;

namespace Application.Models
{
    /// <summary>Groups the repositories, access policy, and clock required for user login authentication.</summary>
    public sealed class UserLoginDependencyContext
    {
        public IUserRepository UserRepository { get; init; }

        public IAccountCredentialRepository CredentialRepository { get; init; }

        public IAccountAccessPolicy AccountAccessPolicy { get; init; }

        public ISystemClock SystemClock { get; init; }
    }
}
