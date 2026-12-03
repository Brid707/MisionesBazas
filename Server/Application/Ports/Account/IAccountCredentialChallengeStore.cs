using System;
using System.Collections.Generic;

using Application.Models;

namespace Application.Ports
{
    /// <summary>Owns bounded, process-local storage and locks for email challenges and reset authorizations.</summary>
    public interface IAccountCredentialChallengeStore
    {
        T ExecuteUnderAccountLock<T>(int accountUserId, Func<T> operation);
        T ExecuteUnderStateLock<T>(Func<T> operation);
        void ExecuteUnderStateLock(Action operation);
        void PurgeExpiredEntries(DateTime challengeCutoffUtc, DateTime authorizationCutoffUtc);
        void PurgeExpiredAuthorizations(DateTime authorizationCutoffUtc);
        IReadOnlyCollection<AccountEmailChallengeState> GetChallengesSnapshot();
        AccountEmailChallengeState FindChallenge(Guid challengeId);
        bool HasChallengeCapacity(Guid challengeId);
        void AddChallenge(AccountEmailChallengeState challenge);
        bool HasResetAuthorizationCapacity(string authorizationDigestKey);
        void AddResetAuthorization(string authorizationDigestKey,
            AccountPasswordResetAuthorizationState authorization);
        AccountPasswordResetAuthorizationState FindResetAuthorization(string authorizationDigestKey);
        void RemoveResetAuthorizationsForAccount(int accountUserId);
    }
}
