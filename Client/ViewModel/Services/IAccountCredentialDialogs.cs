using ViewModel.Models;

namespace ViewModel.Services
{
    /// <summary>Opens credential dialogs without exposing WPF window types to ViewModels.</summary>
    public interface IAccountCredentialDialogs
    {
        bool VerifyRegistration(AccountEmailChallengeContext context);
        /// <summary>Returns whether the caller must leave recovery and sign in again.</summary>
        bool ResetPassword(string authorizationToken);
        /// <summary>Returns whether the caller must clear its local session and sign in again.</summary>
        bool ChangeOwnPassword();
    }
}
