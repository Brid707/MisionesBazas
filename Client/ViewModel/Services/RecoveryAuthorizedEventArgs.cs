using System;

namespace ViewModel.Services
{
    /// <summary>Carries the one-use permission that allows a password reset.</summary>
    public sealed class RecoveryAuthorizedEventArgs : EventArgs
    {
        public RecoveryAuthorizedEventArgs(string authorizationToken)
        {
            AuthorizationToken = authorizationToken;
        }

        public string AuthorizationToken { get; }
    }
}
