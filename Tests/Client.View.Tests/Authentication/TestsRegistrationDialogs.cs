using System;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Markup;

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
    public sealed class TestsRegistrationDialogs
    {
        [TestCase("Xaml")]
        [TestCase("Resource")]
        [TestCase("File")]
        [TestCase("Window")]
        public void VerifyRegistration_WindowCannotOpen_TranslatesPresentationFailure(string failureKind)
        {
            AccountEmailChallengeContext context = CreateContext();
            var dialogs = new WpfAccountCredentialDialogService(CreateModel, model => FailWindowCreation(failureKind),
                IgnoreWindow);

            TestDelegate operation = () => dialogs.IsRegistrationVerified(context);

            Assert.Throws<AccountCredentialDialogException>(operation);
        }

        [Test]
        public void VerifyRegistration_WindowCreationFails_DisposesChallengeModel()
        {
            AccountEmailChallengeContext context = CreateContext();
            EmailVerificationViewModel model = CreateModel(context);
            model.VerificationCode = "123456";
            var dialogs = new WpfAccountCredentialDialogService(challenge => model,
                challenge => throw new XamlParseException(), IgnoreWindow);

            ExceptionCapture.Capture<AccountCredentialDialogException>(() => dialogs.IsRegistrationVerified(context));

            Assert.That(model.ConfirmCodeCommand.CanExecute(null), Is.False);
        }

        [TestCase("es-MX", "Credential_Error_EmailVerificationUnconfirmed")]
        [TestCase("en-US", "Credential_Error_EmailVerificationUnconfirmed")]
        [TestCase("es-MX", "Credential_Error_RegistrationUnconfirmed")]
        [TestCase("en-US", "Credential_Error_RegistrationUnconfirmed")]
        [TestCase("es-MX", "Credential_Error_RegistrationVerificationUnavailable")]
        [TestCase("en-US", "Credential_Error_RegistrationVerificationUnavailable")]
        public void RegistrationFeedback_SelectedCulture_HasLocalizedText(string cultureName, string resourceKey)
        {
            CultureInfo culture = CultureInfo.GetCultureInfo(cultureName);

            string message = Resources.ResourceManager.GetString(resourceKey, culture);

            Assert.That(message, Is.Not.Null.And.Not.Empty);
        }

        private static AccountEmailChallengeContext CreateContext()
        {
            return new AccountEmailChallengeContext(new AccountCredentialResult
            {
                Status = AccountCredentialClientStatus.ChallengeIssued,
                ChallengeId = Guid.NewGuid(),
                MaskedEmail = "pil***@example.com",
                NextResendAllowedAtUtc = DateTime.UtcNow.AddMinutes(1)
            }, "pilot@example.com", true);
        }

        private static EmailVerificationViewModel CreateModel(AccountEmailChallengeContext context)
        {
            return new EmailVerificationViewModel(new AccountCredentialUiContext
            {
                Dialogs = Substitute.For<IAccountCredentialDialogService>()
            }, context);
        }

        private static void IgnoreWindow(Window window)
        {
        }

        private static Window FailWindowCreation(string failureKind)
        {
            switch (failureKind)
            {
                case "Xaml":
                    throw new XamlParseException();
                case "Resource":
                    throw new ResourceReferenceKeyNotFoundException();
                case "File":
                    throw new IOException();
                default:
                    throw new InvalidOperationException();
            }
        }
    }
}
