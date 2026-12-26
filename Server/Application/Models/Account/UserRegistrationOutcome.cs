using System;

namespace Application.Models
{
    /// <summary>
    /// Represents the outcome of a user registration operation executed within the application core.
    /// </summary>
    public sealed class UserRegistrationOutcome
    {
        private const int MinimumCreatedUserId = 1;
        private const int SuccessErrorCode = 0;
        private const string MissingMessageError = "A registration outcome requires a non-empty descriptive message.";

        private UserRegistrationOutcome(int createdUserId, string message)
        {
            IsSuccess = true;
            ErrorCode = SuccessErrorCode;
            CreatedUserId = createdUserId;
            Message = message;
        }

        private UserRegistrationOutcome(bool isSuccess, int errorCode, string message)
        {
            IsSuccess = isSuccess;
            ErrorCode = errorCode;
            Message = message;
        }

        public bool IsSuccess { get; }

        public string Message { get; }

        public int ErrorCode { get; }

        public int? CreatedUserId { get; }

        public static UserRegistrationOutcome CreateSucceeded(int createdUserId, string message)
        {
            if (createdUserId < MinimumCreatedUserId)
            {
                throw new ArgumentOutOfRangeException(nameof(createdUserId));
            }

            if (string.IsNullOrWhiteSpace(message))
            {
                throw new ArgumentException(MissingMessageError, nameof(message));
            }

            return new UserRegistrationOutcome(createdUserId, message);
        }

        public static UserRegistrationOutcome CreateFailed(int errorCode, string message)
        {
            if (errorCode <= SuccessErrorCode)
            {
                throw new ArgumentOutOfRangeException(nameof(errorCode));
            }

            if (string.IsNullOrWhiteSpace(message))
            {
                throw new ArgumentException(MissingMessageError, nameof(message));
            }

            return new UserRegistrationOutcome(false, errorCode, message);
        }
    }
}
