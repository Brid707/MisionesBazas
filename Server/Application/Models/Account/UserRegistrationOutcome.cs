using System;

namespace Application.Models
{
    /// <summary>
    /// Represents the outcome of a user registration operation executed within the application core.
    /// </summary>
    public sealed class UserRegistrationOutcome
    {
        private const int MinimumCreatedUserId = 1;

        private UserRegistrationOutcome(int createdUserId)
        {
            IsSuccess = true;
            FailureReason = AccountOperationFailureReason.None;
            CreatedUserId = createdUserId;
        }

        private UserRegistrationOutcome(AccountOperationFailureReason failureReason)
        {
            IsSuccess = false;
            FailureReason = failureReason;
        }

        public bool IsSuccess { get; }

        public AccountOperationFailureReason FailureReason { get; }

        public int? CreatedUserId { get; }

        public static UserRegistrationOutcome CreateSucceeded(int createdUserId)
        {
            if (createdUserId < MinimumCreatedUserId)
            {
                throw new ArgumentOutOfRangeException(nameof(createdUserId));
            }

            return new UserRegistrationOutcome(createdUserId);
        }

        public static UserRegistrationOutcome CreateFailed(AccountOperationFailureReason failureReason)
        {
            if (failureReason == AccountOperationFailureReason.None)
            {
                throw new ArgumentOutOfRangeException(nameof(failureReason));
            }

            return new UserRegistrationOutcome(failureReason);
        }
    }
}
