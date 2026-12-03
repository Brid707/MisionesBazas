using System;

namespace Application.Models
{
    public sealed class ChatModerationPersistenceException : Exception
    {
        public ChatModerationPersistenceException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
