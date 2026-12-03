namespace Application.Models
{
    public enum LoginAuthenticationStatus
    {
        InvalidCredentials,
        Succeeded,
        EmailVerificationRequired,
        AccountBanned
    }
}
