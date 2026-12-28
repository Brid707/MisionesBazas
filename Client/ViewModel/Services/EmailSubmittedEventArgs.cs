using System;
using ViewModel.Models;

namespace ViewModel.Services
{
    /// <summary>
    /// Carries the issued email challenge when advancing to password recovery.
    /// </summary>
    public sealed class EmailSubmittedEventArgs : EventArgs
    {
        public EmailSubmittedEventArgs(AccountEmailChallengeContext challengeContext)
        {
            ChallengeContext = challengeContext;
        }

        public AccountEmailChallengeContext ChallengeContext { get; }
    }
}
