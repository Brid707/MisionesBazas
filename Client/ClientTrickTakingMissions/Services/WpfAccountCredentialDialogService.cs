using System;
using System.IO;
using System.Windows;
using System.Windows.Markup;

using View.Views;
using ViewModel.Models;
using ViewModel.Services;
using ViewModel.ViewModels;

namespace View.Services
{
    /// <summary>Composes modal credential views without leaking Window types into presentation logic.</summary>
    internal sealed class WpfAccountCredentialDialogService : IAccountCredentialDialogService
    {
        private const string VerificationDialogFailureMessage = "The registration verification dialog could not open.";
        private readonly Func<AccountCredentialUiContext> _createCredentialServices;
        private readonly Func<AccountEmailChallengeContext, EmailVerificationViewModel> _createVerificationModel;
        private readonly Func<EmailVerificationViewModel, Window> _createVerificationWindow;
        private readonly Action<Window> _showWindow;

        public WpfAccountCredentialDialogService(Func<AccountCredentialUiContext> createCredentialServices)
        {
            _createCredentialServices = createCredentialServices;
            _createVerificationModel = context => new EmailVerificationViewModel(createCredentialServices(), context);
            _createVerificationWindow = model => new EmailVerificationWindow(model);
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

        public bool IsRegistrationVerified(AccountEmailChallengeContext context)
        {
            using (EmailVerificationViewModel model = _createVerificationModel(context))
            {
                ShowRegistrationWindow(model);
                return model.HasEmailBeenVerified;
            }
        }

        private void ShowRegistrationWindow(EmailVerificationViewModel model)
        {
            try
            {
                _showWindow(_createVerificationWindow(model));
            }
            catch (XamlParseException ex)
            {
                throw new AccountCredentialDialogException(VerificationDialogFailureMessage, ex);
            }
            catch (ResourceReferenceKeyNotFoundException ex)
            {
                throw new AccountCredentialDialogException(VerificationDialogFailureMessage, ex);
            }
            catch (IOException ex)
            {
                throw new AccountCredentialDialogException(VerificationDialogFailureMessage, ex);
            }
            catch (InvalidOperationException ex)
            {
                throw new AccountCredentialDialogException(VerificationDialogFailureMessage, ex);
            }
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
