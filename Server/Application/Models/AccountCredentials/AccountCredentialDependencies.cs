using Application.Ports;

namespace Application.Models
{
    /// <summary>Groups the related account-credential ports at the server composition root.</summary>
    public sealed class AccountCredentialDependencies
    {
        public IAccountCredentialChallengeStore Challenges { get; set; }
        public IAccountCredentialRepository Repository { get; set; }
        public IAccountCredentialCryptography Cryptography { get; set; }
        public IAccountAccessPolicy AccountAccess { get; set; }
        public IBlockedAccountEmailRepository BlockedEmails { get; set; }
        public ISystemClock SystemClock { get; set; }
        public IIdentifierGenerator IdentifierGenerator { get; set; }
    }
}
