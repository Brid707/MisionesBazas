using Application.Ports;

namespace Application.Models
{
    /// <summary>Groups the related account-credential ports at the server composition root.</summary>
    public sealed class AccountCredentialDependencyContext
    {
        public IAccountCredentialChallengeStore Challenges { get; init; }

        public IAccountCredentialRepository Repository { get; init; }

        public IAccountCredentialCryptography Cryptography { get; init; }

        public IAccountAccessPolicy AccountAccess { get; init; }

        public IBlockedAccountEmailRepository BlockedEmails { get; init; }

        public ISystemClock SystemClock { get; init; }

        public IIdentifierGenerator IdentifierGenerator { get; init; }
    }
}
