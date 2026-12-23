using System.Threading;

using Model.Services;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions.Ports;
using ViewModel.Models;
using ViewModel.Services;
using ViewModel.ViewModels;

namespace Client.ViewModel.Tests
{
    [TestFixture]
    public sealed class TestsLoginViewModel
    {
        private const string CredentialFeedbackPrefix = "Credential_";

        [TestCase(AuthenticationErrorType.ConnectionFailed, "ConnectionFailed")]
        [TestCase(AuthenticationErrorType.Timeout, "ConnectionTimeout")]
        [TestCase(AuthenticationErrorType.ClientConfigurationInvalid, "ClientConfigurationInvalid")]
        [Apartment(ApartmentState.STA)]
        public void ConnectionErrorOccurred_ConnectionFailure_UpdatesFeedback(
            AuthenticationErrorType errorType, string expectedStatus)
        {
            IAuthenticationClient authenticationClient = Substitute.For<IAuthenticationClient>();
            using (LoginViewModel model = CreateLoginViewModel(authenticationClient))
            {
                model.IsLoading = true;

                authenticationClient.ConnectionErrorOccurred += Raise.EventWith(
                    new ConnectionErrorEventArgs(errorType));

                Assert.That(model.EmailVerificationFeedbackKey,
                    Is.EqualTo(CredentialFeedbackPrefix + expectedStatus));
            }
        }

        [Test]
        [Apartment(ApartmentState.STA)]
        public void ConnectionErrorOccurred_RequestFails_ResetsLoading()
        {
            IAuthenticationClient authenticationClient = Substitute.For<IAuthenticationClient>();
            using (LoginViewModel model = CreateLoginViewModel(authenticationClient))
            {
                model.IsLoading = true;

                authenticationClient.ConnectionErrorOccurred += Raise.EventWith(
                    new ConnectionErrorEventArgs(AuthenticationErrorType.Timeout));

                Assert.That(model.IsLoading, Is.False);
            }
        }

        [Test]
        [Apartment(ApartmentState.STA)]
        public void ConnectionErrorOccurred_RequestFails_AllowsManualRetry()
        {
            IAuthenticationClient authenticationClient = Substitute.For<IAuthenticationClient>();
            using (LoginViewModel model = CreateLoginViewModel(authenticationClient))
            {
                model.IsLoading = true;

                authenticationClient.ConnectionErrorOccurred += Raise.EventWith(
                    new ConnectionErrorEventArgs(AuthenticationErrorType.Timeout));

                Assert.That(model.LoginCommand.CanExecute(null), Is.True);
            }
        }

        private static LoginViewModel CreateLoginViewModel(IAuthenticationClient authenticationClient)
        {
            ViewModelUiServices uiServices = new ViewModelUiServices(Substitute.For<INavigationService>(),
                Substitute.For<IDialogService>(), Substitute.For<ILoggerService>());
            LoginViewModelDependencies dependencies = new LoginViewModelDependencies
            {
                UiServices = uiServices,
                ChatModerationPresenter = Substitute.For<IChatModerationPresenter>(),
                AccountCredentials = new AccountCredentialUiServices(),
                AuthenticationClient = authenticationClient
            };

            return new LoginViewModel(dependencies);
        }
    }
}
