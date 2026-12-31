using ViewModel.Constants;
using ViewModel.Models;
using ViewModel.Services;

namespace ViewModel.ViewModels
{
    /// <summary>Exchanges a recovery code for a limited reset permission before opening password entry.</summary>
    public sealed class RecoverPasswordViewModel : EmailChallengeViewModel
    {
        private const string ResetDialogFailureTemplate =
            "Password reset presentation failed. ExceptionType={ExceptionType}.";
        private readonly AccountCredentialUiContext _services;

        public RecoverPasswordViewModel(AccountCredentialUiContext services, AccountEmailChallengeContext context)
            : base(services, context)
        {
            _services = services;
            RecoveryAuthorized += OnRecoveryAuthorized;
        }

        private void OnRecoveryAuthorized(object sender, RecoveryAuthorizedEventArgs e)
        {
            try
            {
                if (_services.Dialogs.IsSignInRequiredAfterReset(e.AuthorizationToken))
                {
                    OnCloseRequested();
                }
                else
                {
                    RequireNewCode(AccountCredentialFeedback.RecoveryResetViewUnavailableKey);
                }
            }
            catch (AccountCredentialDialogException ex)
            {
                _services.Logger?.Warning(ResetDialogFailureTemplate,
                    ex.InnerException?.GetType().Name ?? ex.GetType().Name);
                RequireNewCode(AccountCredentialFeedback.RecoveryResetViewUnavailableKey);
            }
        }
    }
}
