using System;

namespace Application.Models
{
    /// <summary>Signals an unexpected failure while shuffling or dealing cards for a mission attempt.</summary>
    public sealed class MatchDeckDealException : Exception
    {
        public MatchDeckDealException()
        {
        }

        public MatchDeckDealException(string message) : base(message)
        {
        }

        public MatchDeckDealException(string message, Exception innerException) : base(message, innerException)
        {
        }
    }
}
