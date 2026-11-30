using System;
using System.Reflection;
using System.ServiceModel;
using System.Threading.Tasks;

using Model.AccountCredentialService;
using Model.Services;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Client.Model.Tests
{
    [TestFixture]
    public sealed class TestsPasswordUpdateUncertainty
    {
        [TestCase(AccountCredentialOperation.ResetPassword, true)]
        [TestCase(AccountCredentialOperation.ChangeOwnPassword, true)]
        [TestCase(AccountCredentialOperation.ResetPassword, false)]
        [TestCase(AccountCredentialOperation.ChangeOwnPassword, false)]
        public void ExecuteSubmittedRequest_LostPasswordReply_ReturnsUnconfirmedResult(
            AccountCredentialOperation operation, bool hasTimedOut)
        {
            IAccountCredentialService remote = Substitute.For<IAccountCredentialService>();
            remote.ResetPassword(Arg.Any<AccountCredentialSubmission>()).Returns(_ => ThrowLostReply(hasTimedOut));
            remote.ChangeOwnPassword(Arg.Any<AccountCredentialSubmission>()).Returns(_ => ThrowLostReply(hasTimedOut));
            var client = new AccountCredentialClient(Substitute.For<ILoggerService>());
            MethodInfo execute = typeof(AccountCredentialClient).GetMethod("ExecuteSubmittedRequest",
                BindingFlags.Instance | BindingFlags.NonPublic);

            var notice = (AccountCredentialNotice)execute.Invoke(client, new object[] { remote, operation,
                new AccountCredentialSubmission() });

            Assert.That(notice.Status, Is.EqualTo("PasswordUpdateUnconfirmed"));
        }

        [TestCase(AccountCredentialOperation.ResetPassword, true)]
        [TestCase(AccountCredentialOperation.ChangeOwnPassword, true)]
        [TestCase(AccountCredentialOperation.ResetPassword, false)]
        [TestCase(AccountCredentialOperation.ChangeOwnPassword, false)]
        public void ExecuteSubmittedRequest_LostPasswordReply_DoesNotResendRequest(
            AccountCredentialOperation operation, bool hasTimedOut)
        {
            IAccountCredentialService remote = Substitute.For<IAccountCredentialService>();
            remote.ResetPassword(Arg.Any<AccountCredentialSubmission>()).Returns(_ => ThrowLostReply(hasTimedOut));
            remote.ChangeOwnPassword(Arg.Any<AccountCredentialSubmission>()).Returns(_ => ThrowLostReply(hasTimedOut));
            var client = new AccountCredentialClient(Substitute.For<ILoggerService>());
            MethodInfo execute = typeof(AccountCredentialClient).GetMethod("ExecuteSubmittedRequest",
                BindingFlags.Instance | BindingFlags.NonPublic);

            var notice = (AccountCredentialNotice)execute.Invoke(client, new object[] { remote, operation,
                new AccountCredentialSubmission() });

            Assert.That(System.Linq.Enumerable.Count(remote.ReceivedCalls()), Is.EqualTo(1));
        }

        private static AccountCredentialNotice ThrowLostReply(bool hasTimedOut)
        {
            if (hasTimedOut)
            {
                throw new TimeoutException();
            }

            throw new CommunicationException();
        }
    }
}
