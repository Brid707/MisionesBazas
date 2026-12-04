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
    public sealed class TestsCredentialClientFailures
    {
        private const string CredentialFeedbackPrefix = "Credential_";

        [TestCase(AuthenticationErrorType.ConnectionFailed, "ConnectionFailed")]
        [TestCase(AuthenticationErrorType.Timeout, "ConnectionTimeout")]
        [TestCase(AuthenticationErrorType.ClientConfigurationInvalid, "ClientConfigurationInvalid")]
        [Apartment(ApartmentState.STA)]
        public void ConnectionErrorOccurred_ConnectionFailure_ShowsLocalizedFeedback(
            AuthenticationErrorType errorType, string expectedStatus)
        {
            IAuthenticationClient authenticationClient = Substitute.For<IAuthenticationClient>();
            using (LoginViewModel model = CreateLoginViewModel(authenticationClient))
            {
                authenticationClient.ConnectionErrorOccurred += Raise.EventWith(
                    new ConnectionErrorEventArgs(errorType));

                Assert.That(model.EmailVerificationFeedbackKey,
                    Is.EqualTo(CredentialFeedbackPrefix + expectedStatus));
            }
        }

        [TestCase(AuthenticationErrorType.ConnectionFailed)]
        [TestCase(AuthenticationErrorType.Timeout)]
        [TestCase(AuthenticationErrorType.ClientConfigurationInvalid)]
        [Apartment(ApartmentState.STA)]
        public void ConnectionErrorOccurred_ConnectionFailure_ReleasesLoadingState(AuthenticationErrorType errorType)
        {
            IAuthenticationClient authenticationClient = Substitute.For<IAuthenticationClient>();
            using (LoginViewModel model = CreateLoginViewModel(authenticationClient))
            {
                model.IsLoading = true;

                authenticationClient.ConnectionErrorOccurred += Raise.EventWith(
                    new ConnectionErrorEventArgs(errorType));

                Assert.That(model.IsLoading, Is.False);
            }
        }

        [TestCase(AuthenticationErrorType.ConnectionFailed)]
        [TestCase(AuthenticationErrorType.Timeout)]
        [TestCase(AuthenticationErrorType.ClientConfigurationInvalid)]
        [Apartment(ApartmentState.STA)]
        public void ConnectionErrorOccurred_ConnectionFailure_AllowsManualRetry(AuthenticationErrorType errorType)
        {
            IAuthenticationClient authenticationClient = Substitute.For<IAuthenticationClient>();
            using (LoginViewModel model = CreateLoginViewModel(authenticationClient))
            {
                model.IsLoading = true;

                authenticationClient.ConnectionErrorOccurred += Raise.EventWith(
                    new ConnectionErrorEventArgs(errorType));

                Assert.That(model.LoginCommand.CanExecute(null), Is.True);
            }
        }

        private static LoginViewModel CreateLoginViewModel(IAuthenticationClient authenticationClient)
        {
            ViewModelUiServices uiServices = new ViewModelUiServices(
                Substitute.For<INavigationService>(),
                Substitute.For<IDialogService>(),
                Substitute.For<ILoggerService>());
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
