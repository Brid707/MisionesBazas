using System;

namespace Application.Models.Friendship
{
    /// <summary>Represents the validated outcome of a social or friendship command in the application layer.</summary>
    public sealed class FriendshipActionOutcome
    {
        private FriendshipActionOutcome(bool isSuccess, FriendshipFailureReason failureReason)
        {
            IsSuccess = isSuccess;
            FailureReason = failureReason;
        }

        public bool IsSuccess { get; }

        public FriendshipFailureReason FailureReason { get; }

        public static FriendshipActionOutcome CreateSucceeded()
        {
            return new FriendshipActionOutcome(true, FriendshipFailureReason.None);
        }

        public static FriendshipActionOutcome CreateFailed(FriendshipFailureReason failureReason)
        {
            if (failureReason == FriendshipFailureReason.None)
            {
                throw new ArgumentOutOfRangeException(nameof(failureReason));
            }

            return new FriendshipActionOutcome(false, failureReason);
        }
    }
}
