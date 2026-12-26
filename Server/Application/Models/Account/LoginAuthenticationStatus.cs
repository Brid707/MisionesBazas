namespace Application.Models
{
    /// <summary>Defines the possible outcomes of an account login authentication attempt.</summary>
    public enum LoginAuthenticationStatus
    {
        InvalidCredentials,
        Succeeded,
        EmailVerificationRequired,
        AccountBanned
    }
}
