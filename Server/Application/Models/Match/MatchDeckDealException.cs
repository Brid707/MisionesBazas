using System;

namespace Application.Models
{
    public sealed class MatchDeckDealException : Exception
    {
        public MatchDeckDealException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
