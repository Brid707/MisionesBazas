using System;

namespace Application.Models
{
    /// <summary>Preserves a storage failure without returning database details to the caller.</summary>
    public sealed class AccountCredentialStorageException : Exception
    {
        public AccountCredentialStorageException()
        {
        }

        public AccountCredentialStorageException(string message) : base(message)
        {
        }

        public AccountCredentialStorageException(string message, Exception innerException) : base(message,
            innerException)
        {
        }
    }
}
