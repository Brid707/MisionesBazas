using System.Threading;
using System.Threading.Tasks;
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
        private const string CredentialFeedbackPrefix = "Credential_Error_";
        private const string SampleEmail = "player@example.com";
        private const string SamplePassword = "fixture-password";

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
                _ = StartPendingLogin(authenticationClient, model);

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
                _ = StartPendingLogin(authenticationClient, model);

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
                TaskCompletionSource<bool> pendingLogin = StartPendingLogin(authenticationClient, model);

                authenticationClient.ConnectionErrorOccurred += Raise.EventWith(
                    new ConnectionErrorEventArgs(AuthenticationErrorType.Timeout));
                pendingLogin.SetResult(false);

                Assert.That(model.LoginCommand.CanExecute(null), Is.True);
            }
        }

        private static TaskCompletionSource<bool> StartPendingLogin(IAuthenticationClient authenticationClient,
            LoginViewModel model)
        {
            TaskCompletionSource<bool> pendingLogin = new TaskCompletionSource<bool>();
            authenticationClient.IsLoginAnsweredAsync(SampleEmail, SamplePassword).Returns(pendingLogin.Task);
            model.Email = SampleEmail;
            model.Password = SamplePassword;
            model.LoginCommand.Execute(null);
            return pendingLogin;
        }

        private static LoginViewModel CreateLoginViewModel(IAuthenticationClient authenticationClient)
        {
            ViewModelUiContext uiServices = new ViewModelUiContext(Substitute.For<INavigationService>(),
                Substitute.For<IDialogService>(), Substitute.For<ILoggerService>());
            LoginViewModelDependencyContext dependencies = new LoginViewModelDependencyContext
            {
                UiServices = uiServices,
                ChatModerationPresenter = Substitute.For<IChatModerationPresenter>(),
                AccountCredentials = new AccountCredentialUiContext(),
                AuthenticationClient = authenticationClient
            };

            return new LoginViewModel(dependencies);
        }
    }
}
