using ViewModel.Models;
using ViewModel.Services;

namespace ViewModel.ViewModels
{
    /// <summary>Exchanges a recovery code for a limited reset permission before opening password entry.</summary>
    public sealed class RecoverPasswordViewModel : EmailChallengeViewModel
    {
        private readonly IAccountCredentialDialogs _dialogs;
        public RecoverPasswordViewModel(AccountCredentialUiServices services, AccountEmailChallengeContext context)
            : base(services, context)
        {
            _dialogs = services.Dialogs;
            RecoveryAuthorized += OpenResetDialog;
        }

        private void OpenResetDialog(string authorizationToken)
        {
            if (_dialogs.ResetPassword(authorizationToken))
            {
                RequestDialogClose();
            }
        }
    }
}
