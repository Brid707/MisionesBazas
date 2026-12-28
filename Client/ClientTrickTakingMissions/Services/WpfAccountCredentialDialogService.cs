using View.Views;
using ViewModel.Models;
using ViewModel.Services;
using ViewModel.ViewModels;

namespace View.Services
{
    /// <summary>Composes modal credential views without leaking Window types into presentation logic.</summary>
    internal sealed class WpfAccountCredentialDialogService : IAccountCredentialDialogService
    {
        public bool IsRegistrationVerified(AccountEmailChallengeContext context)
        {
            var model = new EmailVerificationViewModel(ClientLoggingRuntime.CreateAccountCredentialServices(), context);
            ModalDialogPresenter.ShowWithActiveOwner(new EmailVerificationWindow(model));
            return model.HasEmailBeenVerified;
        }

        public bool IsSignInRequiredAfterReset(string authorizationToken)
        {
            var model = new PasswordResetViewModel(ClientLoggingRuntime.CreateAccountCredentialServices(),
                authorizationToken);
            ModalDialogPresenter.ShowWithActiveOwner(new PasswordResetWindow(model));
            return model.IsSignInRequired;
        }

        public bool IsSignInRequiredAfterPasswordChange()
        {
            var model = new ChangePasswordViewModel(ClientLoggingRuntime.CreateAccountCredentialServices());
            ModalDialogPresenter.ShowWithActiveOwner(new ChangePasswordWindow(model));
            return model.IsSignInRequired;
        }
    }
}
