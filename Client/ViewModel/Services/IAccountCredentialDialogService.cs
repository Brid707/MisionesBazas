using ViewModel.Models;

namespace ViewModel.Services
{
    /// <summary>Opens credential dialogs without exposing WPF window types to ViewModels.</summary>
    public interface IAccountCredentialDialogService
    {
        /// <summary>Opens the code entry dialog and returns whether the email was verified.</summary>
        bool IsRegistrationVerified(AccountEmailChallengeContext context);

        /// <summary>Opens the reset dialog and returns whether the caller must sign in again.</summary>
        bool IsSignInRequiredAfterReset(string authorizationToken);

        /// <summary>Opens the change dialog and returns whether the caller must sign in again.</summary>
        bool IsSignInRequiredAfterPasswordChange();
    }
}
