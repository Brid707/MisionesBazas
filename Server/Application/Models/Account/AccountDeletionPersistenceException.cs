using System;

namespace Application.Models
{
    /// <summary>Preserves storage diagnostics and whether the commit acknowledgement could have been lost.</summary>
    public sealed class AccountDeletionPersistenceException : Exception
    {
        public AccountDeletionPersistenceException()
        {
        }

        public AccountDeletionPersistenceException(string message) : base(message)
        {
        }

        public AccountDeletionPersistenceException(string message, Exception innerException)
            : base(message, innerException)
        {
        }

        public AccountDeletionPersistenceException(string message, Exception innerException, bool hasCommitStarted)
            : base(message, innerException)
        {
            HasCommitStarted = hasCommitStarted;
        }

        public bool HasCommitStarted { get; }
    }
}
