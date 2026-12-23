using System;

namespace Application.Models
{
    /// <summary>Identifies account storage failures while preserving existing invalid-operation handlers.</summary>
    public sealed class UserAccountStorageException : InvalidOperationException
    {
        public UserAccountStorageException()
        {
        }

        public UserAccountStorageException(string message) : base(message)
        {
        }

        public UserAccountStorageException(string message, Exception innerException) : base(message, innerException)
        {
        }
    }
}
