using System;

namespace Application.Models
{
    /// <summary>
    /// Represents the outcome of a user account deactivation operation executed within the application core.
    /// </summary>
    public sealed class UserDeactivationOutcome
    {
        private const int SuccessErrorCode = 0;
        private const string MissingMessageError = "A deactivation outcome requires a non-empty descriptive message.";

        private UserDeactivationOutcome(bool isSuccess, int errorCode, string message)
        {
            IsSuccess = isSuccess;
            ErrorCode = errorCode;
            Message = message;
        }

        public bool IsSuccess { get; }

        public string Message { get; }

        public int ErrorCode { get; }

        public static UserDeactivationOutcome CreateSucceeded(string message)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                throw new ArgumentException(MissingMessageError, nameof(message));
            }

            return new UserDeactivationOutcome(true, SuccessErrorCode, message);
        }

        public static UserDeactivationOutcome CreateFailed(int errorCode, string message)
        {
            if (errorCode <= SuccessErrorCode)
            {
                throw new ArgumentOutOfRangeException(nameof(errorCode));
            }

            if (string.IsNullOrWhiteSpace(message))
            {
                throw new ArgumentException(MissingMessageError, nameof(message));
            }

            return new UserDeactivationOutcome(false, errorCode, message);
        }
    }
}
