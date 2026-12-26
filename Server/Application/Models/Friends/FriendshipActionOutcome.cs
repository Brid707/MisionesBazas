using System;

namespace Application.Models.Friendship
{
    /// <summary>Represents the validated outcome of a social or friendship command in the application layer.</summary>
    public sealed class FriendshipActionOutcome
    {
        private const int SuccessErrorCode = 0;
        private const string MissingMessageError = "A friendship outcome requires a non-empty descriptive message.";

        private FriendshipActionOutcome(bool isSuccess, int errorCode, string message)
        {
            IsSuccess = isSuccess;
            ErrorCode = errorCode;
            Message = message;
        }

        public bool IsSuccess { get; }

        public string Message { get; }

        public int ErrorCode { get; }

        public static FriendshipActionOutcome CreateSucceeded(string message)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                throw new ArgumentException(MissingMessageError, nameof(message));
            }

            return new FriendshipActionOutcome(true, SuccessErrorCode, message);
        }

        public static FriendshipActionOutcome CreateFailed(int errorCode, string message)
        {
            if (errorCode <= SuccessErrorCode)
            {
                throw new ArgumentOutOfRangeException(nameof(errorCode));
            }

            if (string.IsNullOrWhiteSpace(message))
            {
                throw new ArgumentException(MissingMessageError, nameof(message));
            }

            return new FriendshipActionOutcome(false, errorCode, message);
        }
    }
}
