using ViewModel.Models;
using ViewModel.Services;

namespace ViewModel.ViewModels
{
    /// <summary>Exchanges a recovery code for a limited reset permission before opening password entry.</summary>
    public sealed class RecoverPasswordViewModel : EmailChallengeViewModel
    {
        private readonly IAccountCredentialDialogService _dialogs;

        public RecoverPasswordViewModel(AccountCredentialUiContext services, AccountEmailChallengeContext context)
            : base(services, context)
        {
            _dialogs = services.Dialogs;
            RecoveryAuthorized += OnRecoveryAuthorized;
        }

        private void OnRecoveryAuthorized(object sender, RecoveryAuthorizedEventArgs e)
        {
            if (_dialogs.IsSignInRequiredAfterReset(e.AuthorizationToken))
            {
                OnCloseRequested();
            }
        }
    }
}
