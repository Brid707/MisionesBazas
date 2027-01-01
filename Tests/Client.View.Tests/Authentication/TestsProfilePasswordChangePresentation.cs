using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Threading;

using Model.Services;
using NSubstitute;
using NUnit.Framework;
using TestSupport;
using View.Properties.Langs;
using View.Services;
using ViewModel.Models;
using ViewModel.Services;
using ViewModel.ViewModels;

namespace Client.View.Tests.Authentication
{
    [TestFixture]
    [Apartment(ApartmentState.STA)]
    [NonParallelizable]
    public sealed class TestsProfilePasswordChangePresentation
    {
        [Test]
        public void ChangePassword_WindowCannotOpen_PreservesCause()
        {
            var original = new XamlParseException();
            var dialogs = new WpfAccountCredentialDialogService(CreateModel,
                model => throw original, IgnoreWindow);

            AccountCredentialDialogException failure = ExceptionCapture.Capture<AccountCredentialDialogException>(
                () => dialogs.IsSignInRequiredAfterPasswordChange());

            Assert.That(failure?.InnerException, Is.SameAs(original));
        }

        [Test]
        public void ChangePassword_WindowCannotOpen_ClearsPasswords()
        {
            ChangePasswordViewModel model = CreateModel();
            model.CurrentPassword = "Current1!";
            var dialogs = new WpfAccountCredentialDialogService(() => model,
                changeModel => throw new XamlParseException(), IgnoreWindow);

            ExceptionCapture.Capture<AccountCredentialDialogException>(
                () => dialogs.IsSignInRequiredAfterPasswordChange());

            Assert.That(model.CurrentPassword, Is.Empty);
        }

        [Test]
        public void NavigateToSignIn_PageFactoryFails_TranslatesFailure()
        {
            var frame = new Frame();

            TestDelegate operation = () => WpfNavigationService.NavigateToSignIn(frame,
                () => throw new XamlParseException());

            Assert.That(operation, Throws.TypeOf<AccountCredentialDialogException>());
        }

        [Test]
        public void NavigateToSignIn_PageMissing_TranslatesFailure()
        {
            var frame = new Frame();

            TestDelegate operation = () => WpfNavigationService.NavigateToSignIn(frame, () => null);

            Assert.That(operation, Throws.TypeOf<AccountCredentialDialogException>());
        }

        [Test]
        public void NavigateToSignIn_NavigationCanceled_ReportsFailure()
        {
            var frame = new Frame();
            frame.Navigating += (_, args) => args.Cancel = true;

            TestDelegate operation = () => WpfNavigationService.NavigateToSignIn(frame, () => new Page());

            Assert.That(operation, Throws.TypeOf<AccountCredentialDialogException>());
        }

        [Test]
        public void NavigateToSignIn_NavigationCompletes_RemovesPrivateHistory()
        {
            var frame = new Frame();
            using (new ElementHost(frame))
            {
                frame.Navigate(new Page());
                FlushNavigation(frame);
                frame.Navigate(new Page());
                FlushNavigation(frame);

                WpfNavigationService.NavigateToSignIn(frame, () => new Page());
                FlushNavigation(frame);

                Assert.That(frame.CanGoBack, Is.False);
            }
        }

        [TestCase("es-MX", "Credential_Error_ChangePasswordNotAllowed")]
        [TestCase("en-US", "Credential_Error_ChangePasswordNotAllowed")]
        [TestCase("es-MX", "Credential_Error_ChangePasswordViewUnavailable")]
        [TestCase("en-US", "Credential_Error_ChangePasswordViewUnavailable")]
        [TestCase("es-MX", "Credential_Error_ChangePasswordSignInUnavailable")]
        [TestCase("en-US", "Credential_Error_ChangePasswordSignInUnavailable")]
        public void PasswordChangeFeedback_SelectedLanguage_HasLocalizedText(string cultureName, string resourceKey)
        {
            CultureInfo culture = CultureInfo.GetCultureInfo(cultureName);

            string text = Resources.ResourceManager.GetString(resourceKey, culture);

            Assert.That(text, Is.Not.Null.And.Not.Empty);
        }

        [Test]
        public void ChangePassword_PresentationFailsAfterUpdate_PreservesSignInRequirement()
        {
            IAccountCredentialClient client = Substitute.For<IAccountCredentialClient>();
            client.ExecuteAsync(AccountCredentialOperation.ChangeOwnPassword,
                Arg.Any<AccountCredentialSubmission>(), Arg.Any<CancellationToken>()).Returns(Task.FromResult(
                    new AccountCredentialResult
                    {
                        Status = AccountCredentialClientStatus.PasswordUpdated
                    }));
            var model = new ChangePasswordViewModel(new AccountCredentialUiContext
            {
                Client = client
            })
            {
                CurrentPassword = "Previous1!",
                NewPassword = "Replacement1!",
                ConfirmPassword = "Replacement1!"
            };
            var dialogs = new WpfAccountCredentialDialogService(() => model, changeModel => null, window =>
            {
                model.ConfirmCommand.Execute(null);
                throw new XamlParseException();
            });

            AccountCredentialDialogException failure = ExceptionCapture.Capture<AccountCredentialDialogException>(
                () => dialogs.IsSignInRequiredAfterPasswordChange());

            Assert.That(failure?.IsSignInRequired, Is.True);
        }

        private static ChangePasswordViewModel CreateModel()
        {
            return new ChangePasswordViewModel(new AccountCredentialUiContext
            {
                Client = Substitute.For<IAccountCredentialClient>()
            });
        }

        private static void IgnoreWindow(Window window)
        {
        }

        private static void FlushNavigation(Frame frame)
        {
            frame.Dispatcher.Invoke(new Action(() =>
            {
            }), DispatcherPriority.ApplicationIdle);
        }
    }
}
