using System;

namespace Application.Models
{
    /// <summary>Separates a completed account lookup from one aborted by a persistence failure.</summary>
    internal sealed class UserAccountLookupResult
    {
        private UserAccountLookupResult(UserAccount account, InvalidOperationException failureException)
        {
            Account = account;
            FailureException = failureException;
        }

        public UserAccount Account { get; }

        public InvalidOperationException FailureException { get; }

        public bool HasDatabaseError => FailureException != null;

        public static UserAccountLookupResult CreateCompleted(UserAccount account)
        {
            return new UserAccountLookupResult(account, null);
        }

        public static UserAccountLookupResult CreateFailed(InvalidOperationException failureException)
        {
            if (failureException == null)
            {
                throw new ArgumentNullException(nameof(failureException));
            }

            return new UserAccountLookupResult(null, failureException);
        }
    }
}
