namespace Model.Services
{
    /// <summary>Represents closed account-credential outcomes including local client transport failures.</summary>
    public enum AccountCredentialClientStatus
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
        PasswordUpdateUnconfirmed = 13,
        ConnectionFailed = 14,
        ConnectionTimeout = 15,
        ClientConfigurationInvalid = 16,
        RegistrationUnconfirmed = 17,
        EmailVerificationUnconfirmed = 18
    }
}
