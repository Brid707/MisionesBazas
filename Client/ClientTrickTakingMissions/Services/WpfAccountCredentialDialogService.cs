using System;
using System.Windows;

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
        private readonly Func<AccountEmailChallengeContext, EmailVerificationViewModel> _createVerificationModel;
        private readonly Func<EmailVerificationViewModel, Window> _createVerificationWindow;
        private readonly Func<string, PasswordResetViewModel> _createResetModel;
        private readonly Func<PasswordResetViewModel, Window> _createResetWindow;
        private readonly Action<Window> _showWindow;

        public WpfAccountCredentialDialogService(Func<AccountCredentialUiContext> createCredentialServices)
        {
            _createCredentialServices = createCredentialServices;
            _createVerificationModel = context => new EmailVerificationViewModel(createCredentialServices(), context);
            _createVerificationWindow = model => new EmailVerificationWindow(model);
            _createResetModel = token => new PasswordResetViewModel(createCredentialServices(), token);
            _createResetWindow = model => new PasswordResetWindow(model);
            _showWindow = ModalDialogPresenter.ShowWithActiveOwner;
        }

        internal WpfAccountCredentialDialogService(
            Func<AccountEmailChallengeContext, EmailVerificationViewModel> createVerificationModel,
            Func<EmailVerificationViewModel, Window> createVerificationWindow, Action<Window> showWindow)
        {
            _createVerificationModel = createVerificationModel;
            _createVerificationWindow = createVerificationWindow;
            _showWindow = showWindow;
        }

        internal WpfAccountCredentialDialogService(Func<string, PasswordResetViewModel> createResetModel,
            Func<PasswordResetViewModel, Window> createResetWindow, Action<Window> showWindow)
        {
            _createResetModel = createResetModel;
            _createResetWindow = createResetWindow;
            _showWindow = showWindow;
        }

        public bool IsRegistrationVerified(AccountEmailChallengeContext context)
        {
            using (EmailVerificationViewModel model = _createVerificationModel(context))
            {
                ShowCredentialWindow(() => _createVerificationWindow(model));
                return model.HasEmailBeenVerified;
            }
        }

        public bool IsSignInRequiredAfterReset(string authorizationToken)
        {
            using (PasswordResetViewModel model = _createResetModel(authorizationToken))
            {
                ShowCredentialWindow(() => _createResetWindow(model));
                return model.IsSignInRequired;
            }
        }

        public bool IsSignInRequiredAfterPasswordChange()
        {
            var model = new ChangePasswordViewModel(_createCredentialServices());
            ModalDialogPresenter.ShowWithActiveOwner(new ChangePasswordWindow(model));
            return model.IsSignInRequired;
        }

        private void ShowCredentialWindow(Func<Window> createWindow)
        {
            AccountCredentialPresentationBoundary.Execute(() =>
            {
                _showWindow(createWindow());
                return true;
            });
        }
    }
}
