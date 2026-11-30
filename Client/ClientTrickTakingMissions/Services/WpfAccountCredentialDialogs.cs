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
        public bool VerifyRegistration(AccountEmailChallengeContext context)
        {
            var model = new EmailVerificationViewModel(ClientLoggingRuntime.CreateAccountCredentialServices(), context);
            Show(new EmailVerification(model));
            return model.WasEmailVerified;
        }

        public bool ResetPassword(string authorizationToken)
        {
            var model = new PasswordResetViewModel(ClientLoggingRuntime.CreateAccountCredentialServices(),
                authorizationToken);
            Show(new PasswordReset(model));
            return model.WasPasswordUpdated;
        }

        public bool ChangeOwnPassword()
        {
            var model = new ChangePasswordViewModel(ClientLoggingRuntime.CreateAccountCredentialServices());
            Show(new ChangePassword(model));
            return model.WasPasswordUpdated;
        }

        private static void Show(Window window)
        {
            window.Owner = Application.Current.Windows.OfType<Window>().FirstOrDefault(candidate =>
                candidate.IsActive) ?? Application.Current.MainWindow;
            window.ShowDialog();
        }
    }
}
