using System.Linq;
using System.Windows;
using View.Views;
using ViewModel.Models;
using ViewModel.Services;
using ViewModel.ViewModels;

namespace View.Services
{
    /// <summary>Composes modal credential views without leaking Window types into presentation logic.</summary>
    internal sealed class WpfAccountCredentialDialogs : IAccountCredentialDialogs
    {
        public bool IsRegistrationVerified(AccountEmailChallengeContext context)
        {
            var model = new EmailVerificationViewModel(ClientLoggingRuntime.CreateAccountCredentialServices(), context);
            Show(new EmailVerification(model));
            return model.HasEmailBeenVerified;
        }

        public bool IsSignInRequiredAfterReset(string authorizationToken)
        {
            var model = new PasswordResetViewModel(ClientLoggingRuntime.CreateAccountCredentialServices(),
                authorizationToken);
            Show(new PasswordReset(model));
            return model.IsSignInRequired;
        }

        public bool IsSignInRequiredAfterPasswordChange()
        {
            var model = new ChangePasswordViewModel(ClientLoggingRuntime.CreateAccountCredentialServices());
            Show(new ChangePasswordWindow(model));
            return model.IsSignInRequired;
        }

        private static void Show(Window window)
        {
            window.Owner = Application.Current.Windows.OfType<Window>().FirstOrDefault(candidate =>
                candidate.IsActive) ?? Application.Current.MainWindow;
            window.ShowDialog();
        }
    }
}
