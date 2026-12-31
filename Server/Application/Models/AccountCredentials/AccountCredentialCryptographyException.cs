using System;

namespace Application.Models
{
    /// <summary>Preserves a credential cryptography failure without exposing provider details through WCF.</summary>
    public sealed class AccountCredentialCryptographyException : Exception
    {
        public AccountCredentialCryptographyException()
        {
        }

        public AccountCredentialCryptographyException(string message) : base(message)
        {
        }

        public AccountCredentialCryptographyException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
