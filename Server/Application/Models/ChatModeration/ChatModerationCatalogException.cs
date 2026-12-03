using System;

namespace Application.Models
{
    public sealed class ChatModerationCatalogException : Exception
    {
        public ChatModerationCatalogException(string failureType, string message, Exception innerException)
            : base(message, innerException)
        {
            FailureType = failureType;
        }

        public string FailureType { get; }
    }
}
