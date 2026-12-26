using System;

namespace Application.Models
{
    /// <summary>Signals a storage failure while recording or querying chat moderation infractions.</summary>
    public sealed class ChatModerationPersistenceException : Exception
    {
        public ChatModerationPersistenceException()
        {
        }

        public ChatModerationPersistenceException(string message) : base(message)
        {
        }

        public ChatModerationPersistenceException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
