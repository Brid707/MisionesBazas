namespace Application.Models
{
    /// <summary>Defines the closed set of application outcomes for email and password credential workflows.</summary>
    public enum AccountCredentialStatus
    {
        Unavailable = 0,
        ChallengeIssued = 1,
        CodeConfirmed = 2,
        EmailVerified = 3,
        PasswordUpdated = 4,
        InvalidInput = 5,
        AccountUnavailable = 6,
        RetryLater = 7,
        InvalidCode = 8,
        CodeExpired = 9,
        AttemptsExceeded = 10,
        CodeUnavailable = 11,
        NotAllowed = 12,
        PasswordUpdateUnconfirmed = 13
    }
}
