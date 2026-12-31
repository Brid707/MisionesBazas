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
    public sealed class TestsPasswordRecoveryPresentation
    {
        private const string AuthorizationToken = "fixture-reset-token";

        [TestCase("Xaml")]
        [TestCase("Resource")]
        [TestCase("File")]
        [TestCase("Window")]
        public void OpenPasswordReset_ViewCreationFails_TranslatesFailure(string failureName)
        {
            var dialogs = new WpfAccountCredentialDialogService(CreateResetModel,
                model => FailWindowCreation(failureName), IgnoreWindow);

            AccountCredentialDialogException failure = ExceptionCapture.Capture<AccountCredentialDialogException>(
                () => dialogs.IsSignInRequiredAfterReset(AuthorizationToken));

            Assert.That(failure.InnerException, Is.Not.Null);
        }

        [Test]
        public void OpenPasswordReset_ViewCreationFails_ClearsPassword()
        {
            PasswordResetViewModel model = CreateResetModel(AuthorizationToken);
            model.NewPassword = "Replacement1!";
            var dialogs = new WpfAccountCredentialDialogService(token => model,
                resetModel => throw new XamlParseException(), IgnoreWindow);

            ExceptionCapture.Capture<AccountCredentialDialogException>(
                () => dialogs.IsSignInRequiredAfterReset(AuthorizationToken));

            Assert.That(model.NewPassword, Is.Empty);
        }

        [Test]
        public void OpenPasswordReset_ViewCloses_DisposesModel()
        {
            PasswordResetViewModel model = CreateResetModel(AuthorizationToken);
            model.NewPassword = "Replacement1!";
            model.ConfirmPassword = model.NewPassword;
            var dialogs = new WpfAccountCredentialDialogService(token => model, resetModel => null, IgnoreWindow);

            dialogs.IsSignInRequiredAfterReset(AuthorizationToken);

            Assert.That(model.ConfirmCommand.CanExecute(null), Is.False);
        }

        [Test]
        public void Execute_PresentationProgrammingDefect_DoesNotHideFailure()
        {
            TestDelegate operation = () => AccountCredentialPresentationBoundary.Execute<Window>(
                () => throw new NullReferenceException());

            Assert.That(operation, Throws.TypeOf<NullReferenceException>());
        }

        [TestCase("es-MX", "Credential_Error_RecoveryViewUnavailable")]
        [TestCase("en-US", "Credential_Error_RecoveryViewUnavailable")]
        [TestCase("es-MX", "Credential_Error_RecoveryResetViewUnavailable")]
        [TestCase("en-US", "Credential_Error_RecoveryResetViewUnavailable")]
        public void RecoveryFeedback_SelectedLanguage_HasLocalizedText(string cultureName, string resourceKey)
        {
            CultureInfo culture = CultureInfo.GetCultureInfo(cultureName);

            string text = Resources.ResourceManager.GetString(resourceKey, culture);

            Assert.That(text, Is.Not.Null.And.Not.Empty);
        }

        private static PasswordResetViewModel CreateResetModel(string authorizationToken)
        {
            return new PasswordResetViewModel(new AccountCredentialUiContext
            {
                Client = Substitute.For<IAccountCredentialClient>()
            }, authorizationToken);
        }

        private static void IgnoreWindow(Window window)
        {
        }

        private static Window FailWindowCreation(string failureName)
        {
            switch (failureName)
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
