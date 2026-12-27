using Application.Models;

namespace Application.Ports
{
    /// <summary>Defines the driving port for account registration, verification and password workflows.</summary>
    public interface IAccountCredentialUseCase
    {
        AccountCredentialOutcome RegisterPendingAccount(AccountCredentialRequest request, string origin);

        AccountCredentialOutcome RequestRegistrationVerification(AccountCredentialRequest request, string origin);

        AccountCredentialOutcome RequestRecovery(AccountCredentialRequest request, string origin);

        AccountCredentialOutcome ResendCode(AccountCredentialRequest request, string origin, bool isRegistration);

        AccountCredentialOutcome ConfirmCode(AccountCredentialRequest request, bool isRegistration);

        AccountCredentialOutcome ResetPassword(AccountCredentialRequest request);

        AccountCredentialOutcome ChangeOwnPassword(AccountCredentialRequest request);
    }
}
