using System;
using Application.Models;

namespace Application.Ports
{
    /// <summary>Owns bounded, process-local email challenges and single-use reset authorizations.</summary>
    public interface IAccountCredentialChallengeStore
    {
        AccountEmailChallengeState IssueChallenge(AccountEmailChallengeIssue issue, int? accountUserId);
        void CancelChallenge(Guid challengeId);
        EmailChallengeConfirmationResult ConfirmChallenge(AccountEmailChallengeConfirmation confirmation,
            Func<int, bool> markEmailVerified);
        bool ReplacePassword(AccountPasswordReplacement replacement, Func<AccountPasswordReplacement,
            bool> persistReplacement);
    }
}
