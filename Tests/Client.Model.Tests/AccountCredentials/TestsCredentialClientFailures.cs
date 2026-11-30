using System;
using System.Linq;
using System.Reflection;
using System.ServiceModel;

using Model.AccountCredentialService;
using Model.Services;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Client.Model.Tests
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
        public void CreateFailure_CategoryAndStage_PreservesPasswordCertainty(string category, string stage,
            string status)
        {
            ILoggerService logger = Substitute.For<ILoggerService>();
            var client = new AccountCredentialClient(logger);
            Type categoryType = typeof(AccountCredentialClient).Assembly
                .GetType("Model.Services.AccountCredentialClientFailure", true);
            MethodInfo classify = typeof(AccountCredentialClient).GetMethod("CreateFailure",
                BindingFlags.Instance | BindingFlags.NonPublic);

            var notice = (AccountCredentialNotice)classify.Invoke(client, new object[] { Enum.Parse(categoryType,
                    category), AccountCredentialOperation.ResetPassword, stage });

            Assert.That(notice.Status, Is.EqualTo(status));
        }

        [TestCase("Connection", "ChannelOpening", "ConnectionFailed")]
        [TestCase("Timeout", "ChannelOpening", "ConnectionTimeout")]
        [TestCase("Configuration", "Configuration", "ClientConfigurationInvalid")]
        [TestCase("Security", "ChannelOpening", "ConnectionFailed")]
        [TestCase("Connection", "Submitted", "PasswordUpdateUnconfirmed")]
        [TestCase("Timeout", "Submitted", "PasswordUpdateUnconfirmed")]
        [TestCase("Security", "Submitted", "PasswordUpdateUnconfirmed")]
        public void CreateFailure_CategoryAndStage_LogsFailureCategory(string category, string stage, string status)
        {
            ILoggerService logger = Substitute.For<ILoggerService>();
            var client = new AccountCredentialClient(logger);
            Type categoryType = typeof(AccountCredentialClient).Assembly
                .GetType("Model.Services.AccountCredentialClientFailure", true);
            MethodInfo classify = typeof(AccountCredentialClient).GetMethod("CreateFailure",
                BindingFlags.Instance | BindingFlags.NonPublic);
            var notice = (AccountCredentialNotice)classify.Invoke(client, new object[] { Enum.Parse(categoryType,
                    category), AccountCredentialOperation.ResetPassword, stage });

            object[] arguments = (object[])logger.ReceivedCalls().Single().GetArguments()[1];

            Assert.That(arguments[0].ToString(), Is.EqualTo(category));
        }

        [TestCase("Connection", "ChannelOpening", "ConnectionFailed")]
        [TestCase("Timeout", "ChannelOpening", "ConnectionTimeout")]
        [TestCase("Configuration", "Configuration", "ClientConfigurationInvalid")]
        [TestCase("Security", "ChannelOpening", "ConnectionFailed")]
        [TestCase("Connection", "Submitted", "PasswordUpdateUnconfirmed")]
        [TestCase("Timeout", "Submitted", "PasswordUpdateUnconfirmed")]
        [TestCase("Security", "Submitted", "PasswordUpdateUnconfirmed")]
        public void CreateFailure_CategoryAndStage_LogsOperation(string category, string stage, string status)
        {
            ILoggerService logger = Substitute.For<ILoggerService>();
            var client = new AccountCredentialClient(logger);
            Type categoryType = typeof(AccountCredentialClient).Assembly
                .GetType("Model.Services.AccountCredentialClientFailure", true);
            MethodInfo classify = typeof(AccountCredentialClient).GetMethod("CreateFailure",
                BindingFlags.Instance | BindingFlags.NonPublic);
            var notice = (AccountCredentialNotice)classify.Invoke(client, new object[] { Enum.Parse(categoryType,
                    category), AccountCredentialOperation.ResetPassword, stage });

            object[] arguments = (object[])logger.ReceivedCalls().Single().GetArguments()[1];

            Assert.That(arguments[1], Is.EqualTo(AccountCredentialOperation.ResetPassword));
        }

        [TestCase("Connection", "ChannelOpening", "ConnectionFailed")]
        [TestCase("Timeout", "ChannelOpening", "ConnectionTimeout")]
        [TestCase("Configuration", "Configuration", "ClientConfigurationInvalid")]
        [TestCase("Security", "ChannelOpening", "ConnectionFailed")]
        [TestCase("Connection", "Submitted", "PasswordUpdateUnconfirmed")]
        [TestCase("Timeout", "Submitted", "PasswordUpdateUnconfirmed")]
        [TestCase("Security", "Submitted", "PasswordUpdateUnconfirmed")]
        public void CreateFailure_CategoryAndStage_LogsSubmissionStage(string category, string stage, string status)
        {
            ILoggerService logger = Substitute.For<ILoggerService>();
            var client = new AccountCredentialClient(logger);
            Type categoryType = typeof(AccountCredentialClient).Assembly
                .GetType("Model.Services.AccountCredentialClientFailure", true);
            MethodInfo classify = typeof(AccountCredentialClient).GetMethod("CreateFailure",
                BindingFlags.Instance | BindingFlags.NonPublic);
            var notice = (AccountCredentialNotice)classify.Invoke(client, new object[] { Enum.Parse(categoryType,
                    category), AccountCredentialOperation.ResetPassword, stage });

            object[] arguments = (object[])logger.ReceivedCalls().Single().GetArguments()[1];

            Assert.That(arguments[2], Is.EqualTo(stage));
        }

        [TestCase(true, "ConnectionTimeout")]
        [TestCase(false, "ConnectionFailed")]
        public void ExecuteSubmittedRequest_RecoveryConnectionFailure_ClassifiesFailure(bool hasTimedOut, string status)
        {
            ILoggerService logger = Substitute.For<ILoggerService>();
            var client = new AccountCredentialClient(logger);
            IAccountCredentialService remote = Substitute.For<IAccountCredentialService>();
            remote.RequestPasswordRecovery(Arg.Any<AccountCredentialSubmission>()).Returns(_
                => ThrowCommunicationFailure(hasTimedOut));
            MethodInfo execute = typeof(AccountCredentialClient).GetMethod("ExecuteSubmittedRequest",
                BindingFlags.Instance | BindingFlags.NonPublic);

            var notice = (AccountCredentialNotice)execute.Invoke(client, new object[] { remote,
                AccountCredentialOperation.RequestPasswordRecovery, new AccountCredentialSubmission
                {
                    Email = "private@example.com"
                } });

            Assert.That(notice.Status, Is.EqualTo(status));
        }

        [TestCase(true, "ConnectionTimeout")]
        [TestCase(false, "ConnectionFailed")]
        public void ExecuteSubmittedRequest_RecoveryConnectionFailure_DoesNotResendRequest(bool hasTimedOut,
            string status)
        {
            ILoggerService logger = Substitute.For<ILoggerService>();
            var client = new AccountCredentialClient(logger);
            IAccountCredentialService remote = Substitute.For<IAccountCredentialService>();
            remote.RequestPasswordRecovery(Arg.Any<AccountCredentialSubmission>()).Returns(_
                => ThrowCommunicationFailure(hasTimedOut));
            MethodInfo execute = typeof(AccountCredentialClient).GetMethod("ExecuteSubmittedRequest",
                BindingFlags.Instance | BindingFlags.NonPublic);

            var notice = (AccountCredentialNotice)execute.Invoke(client, new object[] { remote,
                AccountCredentialOperation.RequestPasswordRecovery, new AccountCredentialSubmission
                {
                    Email = "private@example.com"
                } });

            Assert.That(remote.ReceivedCalls().Count(call => call.GetMethodInfo().Name
                == nameof(IAccountCredentialService.RequestPasswordRecovery)), Is.EqualTo(1));
        }

        [TestCase(true, "ConnectionTimeout")]
        [TestCase(false, "ConnectionFailed")]
        public void ExecuteSubmittedRequest_RecoveryConnectionFailure_DoesNotLogRecipient(bool hasTimedOut,
            string status)
        {
            ILoggerService logger = Substitute.For<ILoggerService>();
            var client = new AccountCredentialClient(logger);
            IAccountCredentialService remote = Substitute.For<IAccountCredentialService>();
            remote.RequestPasswordRecovery(Arg.Any<AccountCredentialSubmission>()).Returns(_
                => ThrowCommunicationFailure(hasTimedOut));
            MethodInfo execute = typeof(AccountCredentialClient).GetMethod("ExecuteSubmittedRequest",
                BindingFlags.Instance | BindingFlags.NonPublic);

            var notice = (AccountCredentialNotice)execute.Invoke(client, new object[] { remote,
                AccountCredentialOperation.RequestPasswordRecovery, new AccountCredentialSubmission
                {
                    Email = "private@example.com"
                } });

            Assert.That(logger.ReceivedCalls().Single().GetArguments()[0].ToString(),
                Does.Not.Contain("private@example.com"));
        }

        private static AccountCredentialNotice ThrowCommunicationFailure(bool hasTimedOut)
        {
            if (hasTimedOut)
            {
                throw new TimeoutException("private@example.com opaque-token");
            }

            throw new CommunicationException("private@example.com opaque-token");
        }

        [TestCase(true)]
        [TestCase(false)]
        public void CloseChannel_CloseFailure_AbortsChannel(bool hasTimedOut)
        {
            ICommunicationObject channel = Substitute.For<ICommunicationObject>();
            channel.State.Returns(CommunicationState.Opened);
            channel.When(connection => connection.Close()).Do(_ => ThrowCloseFailure(hasTimedOut));

            GameChannelCloser.CloseChannel(channel, Substitute.For<ILoggerService>());

            Assert.That(channel.ReceivedCalls().Count(call => call.GetMethodInfo().Name == "Abort"), Is.EqualTo(1));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void CloseChannel_CloseFailure_DoesNotPropagateFailure(bool hasTimedOut)
        {
            ICommunicationObject channel = Substitute.For<ICommunicationObject>();
            channel.State.Returns(CommunicationState.Opened);
            channel.When(connection => connection.Close()).Do(_ => ThrowCloseFailure(hasTimedOut));

            TestDelegate closeChannel = () => GameChannelCloser.CloseChannel(channel, Substitute.For<ILoggerService>());

            Assert.That(closeChannel, Throws.Nothing);
        }

        private static void ThrowCloseFailure(bool hasTimedOut)
        {
            if (hasTimedOut)
            {
                throw new TimeoutException();
            }

            throw new CommunicationException();
        }
    }
}
