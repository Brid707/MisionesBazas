using System;

namespace Model.Services
{
    public sealed class MatchClientException : Exception
    {
        public MatchClientException(MatchClientFailureDetail detail, Exception innerException = null)
            : base(detail?.Message, innerException)
        {
            Detail = detail ?? new MatchClientFailureDetail();
        }

        public MatchClientFailureDetail Detail { get; }
    }
}
