using System;

namespace Model.Services
{
    /// <summary>Identifies unavailable social storage without treating the account session as revoked.</summary>
    public sealed class SocialQueryUnavailableException : InvalidOperationException
    {
        public SocialQueryUnavailableException()
        {
        }

        public SocialQueryUnavailableException(string message) : base(message)
        {
        }

        public SocialQueryUnavailableException(string message, Exception innerException) : base(message, innerException)
        {
        }
    }
}
