using System;

namespace Model.Services
{
    /// <summary>Reports that a match request was rejected or could not be completed over the lobby channel.</summary>
    public sealed class MatchClientException : Exception
    {
        public MatchClientException() : this(new MatchClientFailureDetail())
        {
        }

        public MatchClientException(string message) : this(message, null)
        {
        }

        public MatchClientException(string message, Exception innerException)
            : this(new MatchClientFailureDetail { Message = message }, innerException)
        {
        }

        public MatchClientException(MatchClientFailureDetail detail, Exception innerException = null)
            : base(detail?.Message, innerException)
        {
            Detail = detail ?? new MatchClientFailureDetail();
        }

        public MatchClientFailureDetail Detail { get; }
    }
}
