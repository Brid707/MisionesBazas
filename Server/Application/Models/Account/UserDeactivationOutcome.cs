using System;

namespace Application.Models
{
    /// <summary>
    /// Represents the outcome of a user account deactivation operation executed within the application core.
    /// </summary>
    public sealed class UserDeactivationOutcome
    {
        private UserDeactivationOutcome(bool isSuccess, AccountOperationFailureReason failureReason)
        {
            IsSuccess = isSuccess;
            FailureReason = failureReason;
        }

        public bool IsSuccess { get; }

        public AccountOperationFailureReason FailureReason { get; }

        public static UserDeactivationOutcome CreateSucceeded()
        {
            return new UserDeactivationOutcome(true, AccountOperationFailureReason.None);
        }

        public static UserDeactivationOutcome CreateFailed(AccountOperationFailureReason failureReason)
        {
            if (failureReason == AccountOperationFailureReason.None)
            {
                throw new ArgumentOutOfRangeException(nameof(failureReason));
            }

            return new UserDeactivationOutcome(false, failureReason);
        }
    }
}
