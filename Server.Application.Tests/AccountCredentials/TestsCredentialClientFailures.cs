using System;
using System.Linq;
using System.Reflection;
using System.ServiceModel;
using Model.AccountCredentialService;
using Model.Services;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Server.Application.Tests.AccountCredentials
{
    [TestFixture]
    public sealed class TestsCredentialClientFailures
    {
        [TestCase("Connection", "ChannelOpening", "ConnectionFailed")]
        [TestCase("Timeout", "ChannelOpening", "ConnectionTimeout")]
        [TestCase("Configuration", "Configuration", "ClientConfigurationInvalid")]
        [TestCase("Security", "ChannelOpening", "ConnectionFailed")]
        [TestCase("Connection", "Submitted", "PasswordUpdateUnconfirmed")]
        [TestCase("Timeout", "Submitted", "PasswordUpdateUnconfirmed")]
        [TestCase("Security", "Submitted", "PasswordUpdateUnconfirmed")]
        public void FailureCategoryAndStage_PreservePasswordCertainty(string category, string stage, string status)
        {
            var logger = Substitute.For<ILoggerService>();
            var client = new AccountCredentialClient(logger);
            Type categoryType = typeof(AccountCredentialClient).Assembly
                .GetType("Model.Services.AccountCredentialClientFailure", true);
            MethodInfo classify = typeof(AccountCredentialClient).GetMethod("CreateFailure",
                BindingFlags.Instance | BindingFlags.NonPublic);
            var notice = (AccountCredentialNotice)classify.Invoke(client, new object[]
            {
                Enum.Parse(categoryType, category), AccountCredentialOperation.ResetPassword, stage
            });
            Assert.That(notice.Status, Is.EqualTo(status));
            object[] arguments = (object[])logger.ReceivedCalls().Single().GetArguments()[1];
            Assert.That(arguments[0].ToString(), Is.EqualTo(category));
            Assert.That(arguments[1], Is.EqualTo(AccountCredentialOperation.ResetPassword));
            Assert.That(arguments[2], Is.EqualTo(stage));
        }

        [TestCase(true, "ConnectionTimeout")]
        [TestCase(false, "ConnectionFailed")]
        public void RecoveryRequest_CommunicationFailure_IsClassifiedAndNotResent(bool timeout, string status)
        {
            var logger = Substitute.For<ILoggerService>();
            var client = new AccountCredentialClient(logger);
            var remote = Substitute.For<IAccountCredentialService>();
            remote.RequestPasswordRecovery(Arg.Any<AccountCredentialSubmission>())
                .Returns(_ => ThrowCommunicationFailure(timeout));
            MethodInfo execute = typeof(AccountCredentialClient).GetMethod("ExecuteSubmittedRequest",
                BindingFlags.Instance | BindingFlags.NonPublic);
            var notice = (AccountCredentialNotice)execute.Invoke(client, new object[]
            {
                remote, AccountCredentialOperation.RequestPasswordRecovery,
                new AccountCredentialSubmission { Email = "private@example.com" }
            });
            Assert.That(notice.Status, Is.EqualTo(status));
            remote.Received(1).RequestPasswordRecovery(Arg.Any<AccountCredentialSubmission>());
            Assert.That(logger.ReceivedCalls().Single().GetArguments()[0].ToString(),
                Does.Not.Contain("private@example.com"));
        }

        private static AccountCredentialNotice ThrowCommunicationFailure(bool timeout)
        {
            if (timeout)
            {
                throw new TimeoutException("private@example.com opaque-token");
            }
            throw new CommunicationException("private@example.com opaque-token");
        }

        [TestCase("ConnectionFailed")]
        [TestCase("ConnectionTimeout")]
        [TestCase("ClientConfigurationInvalid")]
        [Apartment(System.Threading.ApartmentState.STA)]
        public void LoginFailure_ShowsLocalizedFeedbackAndAllowsManualRetry(string status)
        {
            var uiServices = new ViewModel.Services.ViewModelUiServices(
                Substitute.For<ViewModel.Services.INavigationService>(),
                Substitute.For<ViewModel.Services.IDialogService>(), Substitute.For<ILoggerService>());
            using (var model = new ViewModel.ViewModels.LoginViewModel(uiServices,
                Substitute.For<ViewModel.Services.IChatModerationPresenter>(),
                new ViewModel.Services.AccountCredentialUiServices()))
            {
                MethodInfo handle = typeof(ViewModel.ViewModels.LoginViewModel).GetMethod("HandleLoginFailure",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                handle.Invoke(model, new object[] { status, "FixtureCategory", "ChannelOpening" });
                Assert.That(model.EmailVerificationFeedbackKey, Is.EqualTo("Credential_" + status));
                Assert.That(model.IsLoading, Is.False);
                Assert.That(model.LoginCommand.CanExecute(null), Is.True);
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ChannelClose_Fails_AbortsWithoutPropagating(bool timeout)
        {
            var channel = Substitute.For<ICommunicationObject>();
            channel.State.Returns(CommunicationState.Opened);
            channel.When(connection => connection.Close()).Do(_ => ThrowCloseFailure(timeout));
            Assert.DoesNotThrow(() => GameChannelCloser.CloseChannel(channel, Substitute.For<ILoggerService>()));
            channel.Received(1).Abort();
        }

        private static void ThrowCloseFailure(bool timeout)
        {
            if (timeout)
            {
                throw new TimeoutException();
            }
            throw new CommunicationException();
        }
    }
}
