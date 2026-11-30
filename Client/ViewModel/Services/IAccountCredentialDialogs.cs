using ViewModel.Models;

namespace ViewModel.Services
{
    /// <summary>Opens credential dialogs without exposing WPF window types to ViewModels.</summary>
    public interface IAccountCredentialDialogs
    {
        bool VerifyRegistration(AccountEmailChallengeContext context);
        bool ResetPassword(string authorizationToken);
        bool ChangeOwnPassword();
    }
}
