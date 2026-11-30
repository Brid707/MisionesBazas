namespace Application.Models
{
    /// <summary>Describes a challenge decision without transport or account identity data.</summary>
    public enum EmailChallengeConfirmationResult
    {
        UnavailableCode,
        Confirmed,
        InvalidCode,
        Expired,
        AttemptsExceeded,
        Unavailable
    }
}
