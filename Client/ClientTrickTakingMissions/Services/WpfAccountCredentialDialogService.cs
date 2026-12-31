using System;
using View.Views;
using ViewModel.Models;
using ViewModel.Services;
using ViewModel.ViewModels;

namespace View.Services
{
    /// <summary>Composes modal credential views without leaking Window types into presentation logic.</summary>
    internal sealed class WpfAccountCredentialDialogService : IAccountCredentialDialogService
    {
        private readonly Func<AccountCredentialUiContext> _createCredentialServices;

        public WpfAccountCredentialDialogService(Func<AccountCredentialUiContext> createCredentialServices)
        {
            _createCredentialServices = createCredentialServices;
        }

        public bool IsRegistrationVerified(AccountEmailChallengeContext context)
        {
            var model = new EmailVerificationViewModel(_createCredentialServices(), context);
            ModalDialogPresenter.ShowWithActiveOwner(new EmailVerificationWindow(model));
            return model.HasEmailBeenVerified;
        }

        public bool IsSignInRequiredAfterReset(string authorizationToken)
        {
            var model = new PasswordResetViewModel(_createCredentialServices(), authorizationToken);
            ModalDialogPresenter.ShowWithActiveOwner(new PasswordResetWindow(model));
            return model.IsSignInRequired;
        }

        public bool IsSignInRequiredAfterPasswordChange()
        {
            var model = new ChangePasswordViewModel(_createCredentialServices());
            ModalDialogPresenter.ShowWithActiveOwner(new ChangePasswordWindow(model));
            return model.IsSignInRequired;
        }
    }
}
