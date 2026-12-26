using System;

namespace Application.Models
{
    /// <summary>Signals a failure while loading or validating the prohibited chat expression catalog.</summary>
    public sealed class ChatModerationCatalogException : Exception
    {
        public ChatModerationCatalogException()
        {
        }

        public ChatModerationCatalogException(string message) : base(message)
        {
        }

        public ChatModerationCatalogException(string message, Exception innerException)
            : base(message, innerException)
        {
        }

        public ChatModerationCatalogException(string failureType, string message, Exception innerException)
            : base(message, innerException)
        {
            FailureType = failureType;
        }

        public string FailureType { get; }
    }
}
