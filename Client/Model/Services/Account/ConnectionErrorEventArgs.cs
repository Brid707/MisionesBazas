using System;

namespace Model.Services
{
    /// <summary>
    /// Carries the categorized error type when a WCF communication fault occurs.
    /// </summary>
    public sealed class ConnectionErrorEventArgs : EventArgs
    {
        public ConnectionErrorEventArgs(AuthenticationErrorType errorType)
        {
            ErrorType = errorType;
        }

        public AuthenticationErrorType ErrorType { get; }
    }
}
