using System;
using System.Reflection;
using System.ServiceModel;
using System.Threading.Tasks;
using Application.Models;
using Application.Ports;
using Application.UseCases;
using Infrastructure.Email;
using Model.AccountCredentialService;
using Model.Services;
using NSubstitute;
using NUnit.Framework;
using Services.Services;
using TrickTakingMissions.Logging.Abstractions.Ports;
using TrickTakingMissions.Rules.Rules;
using ViewModel.Services;
using ViewModel.ViewModels;

namespace Server.Application.Tests.AccountCredentials
{
    [TestFixture]
    public sealed class TestsPasswordUpdateUncertainty
    {
        [TestCase(AccountCredentialOperation.ResetPassword, true)]
        [TestCase(AccountCredentialOperation.ChangeOwnPassword, true)]
        [TestCase(AccountCredentialOperation.ResetPassword, false)]
        [TestCase(AccountCredentialOperation.ChangeOwnPassword, false)]
        public void Client_LostReply_ReturnsUnconfirmedWithoutResending(AccountCredentialOperation operation,
            bool timeout)
        {
            var remote = Substitute.For<IAccountCredentialService>();
            remote.ResetPassword(Arg.Any<AccountCredentialSubmission>()).Returns(_ => ThrowLostReply(timeout));
            remote.ChangeOwnPassword(Arg.Any<AccountCredentialSubmission>()).Returns(_ => ThrowLostReply(timeout));
            var client = new AccountCredentialClient(Substitute.For<ILoggerService>());
            MethodInfo execute = typeof(AccountCredentialClient).GetMethod("ExecuteSubmittedRequest",
                BindingFlags.Instance | BindingFlags.NonPublic);
            var notice = (AccountCredentialNotice)execute.Invoke(client,
                new object[] { remote, operation, new AccountCredentialSubmission() });
            Assert.That(notice.Status, Is.EqualTo("PasswordUpdateUnconfirmed"));
            Assert.That(System.Linq.Enumerable.Count(remote.ReceivedCalls()), Is.EqualTo(1));
        }

        private static AccountCredentialNotice ThrowLostReply(bool timeout)
        {
            if (timeout)
            {
                throw new TimeoutException();
            }
            throw new CommunicationException();
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Recovery_StorageReplyLost_ReportsUncertaintyAndDoesNotReusePermission(bool writeCommitted)
        {
            var store = new MemoryAccountCredentialChallengeStore();
            Guid challengeId = Guid.NewGuid();
            DateTime now = DateTime.UtcNow;
            var digest = new byte[] { 1 };
            store.IssueChallenge(new AccountEmailChallengeIssue
            {
                ChallengeId = challengeId, Purpose = AccountCredentialRules.PasswordRecoveryPurpose,
                RequestedAtUtc = now, VerificationCodeDigest = digest, RecipientEmailDigest = digest,
                RequesterDigest = digest
            }, 7);
            store.ConfirmChallenge(new AccountEmailChallengeConfirmation
            {
                ChallengeId = challengeId, Purpose = AccountCredentialRules.PasswordRecoveryPurpose,
                EvaluatedAtUtc = now, VerificationCodeDigest = digest, ResetAuthorizationDigest = digest
            }, _ => true);
            var repository = Substitute.For<IAccountCredentialRepository>();
            int committedWrites = 0;
            repository.ReplacePassword(Arg.Any<AccountPasswordReplacement>()).Returns(_ =>
                SimulateStorageFailure(writeCommitted, ref committedWrites));
            var cryptography = Substitute.For<IAccountCredentialCryptography>();
            cryptography.ComputeDigest(Arg.Any<string>()).Returns(digest);
            var coordinator = new AccountCredentialCoordinator(new AccountCredentialDependencies
            {
                Challenges = store, Repository = repository, Cryptography = cryptography,
                AccountAccess = Substitute.For<IAccountAccessPolicy>()
            }, Substitute.For<ITransactionalEmailSender>());
            var service = new AccountCredentialService(coordinator, Substitute.For<ILoggerService>());
            var submission = new Services.DataContracts.AccountCredentialSubmission
            {
                NewPassword = "ValidPass1!", PasswordResetAuthorizationToken = "opaque-permission"
            };
            Assert.That(service.ResetPassword(submission).Status, Is.EqualTo("PasswordUpdateUnconfirmed"));
            Assert.That(service.ResetPassword(submission).Status, Is.EqualTo("NotAllowed"));
            repository.Received(1).ReplacePassword(Arg.Any<AccountPasswordReplacement>());
            Assert.That(committedWrites, Is.EqualTo(writeCommitted ? 1 : 0));
        }

        private static bool SimulateStorageFailure(bool committed, ref int writes)
        {
            if (committed)
            {
                writes++;
            }
            throw new AccountCredentialStorageException("Controlled fixture storage failure.");
        }

        [TestCase("PasswordUpdated", true)]
        [TestCase("NotAllowed", false)]
        [TestCase("Unavailable", false)]
        [TestCase("ConnectionFailed", false)]
        [TestCase("ConnectionTimeout", false)]
        [TestCase("ClientConfigurationInvalid", false)]
        [Apartment(System.Threading.ApartmentState.STA)]
        public void PasswordDialog_DefiniteOutcome_DoesNotReportUncertainty(string status, bool succeeded)
        {
            var client = Substitute.For<IAccountCredentialClient>();
            client.ExecuteAsync(Arg.Any<AccountCredentialOperation>(), Arg.Any<AccountCredentialSubmission>())
                .Returns(Task.FromResult(new AccountCredentialNotice { Status = status }));
            using (var model = new ChangePasswordViewModel(new AccountCredentialUiServices { Client = client }))
            {
                model.CurrentPassword = "PreviousPass1!";
                model.NewPassword = "ValidPass1!";
                model.ConfirmPassword = model.NewPassword;
                model.ConfirmCommand.Execute(null);
                Assert.That(model.WasPasswordUpdated, Is.EqualTo(succeeded));
                Assert.That(model.RequiresSignIn, Is.EqualTo(succeeded));
                Assert.That(model.IsPasswordUpdateUnconfirmed, Is.False);
                Assert.That(model.FeedbackResourceKey, Is.EqualTo("Credential_" + status));
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        [Apartment(System.Threading.ApartmentState.STA)]
        public void PasswordDialog_Unconfirmed_ClearsInputsAndBlocksResubmission(bool requiresCurrentPassword)
        {
            var client = Substitute.For<IAccountCredentialClient>();
            client.ExecuteAsync(Arg.Any<AccountCredentialOperation>(), Arg.Any<AccountCredentialSubmission>())
                .Returns(Task.FromResult(new AccountCredentialNotice { Status = "PasswordUpdateUnconfirmed" }));
            var services = new AccountCredentialUiServices { Client = client };
            using (AccountPasswordEntryViewModel model = requiresCurrentPassword
                ? (AccountPasswordEntryViewModel)new ChangePasswordViewModel(services)
                : new PasswordResetViewModel(services, "opaque-permission"))
            {
                model.CurrentPassword = "PreviousPass1!";
                model.NewPassword = "ValidPass1!";
                model.ConfirmPassword = model.NewPassword;
                model.ConfirmCommand.Execute(null);
                Assert.That(model.IsPasswordUpdateUnconfirmed, Is.True);
                Assert.That(model.WasPasswordUpdated, Is.False);
                Assert.That(model.RequiresSignIn, Is.True);
                Assert.That(model.CurrentPassword, Is.Empty);
                Assert.That(model.NewPassword, Is.Empty);
                Assert.That(model.ConfirmPassword, Is.Empty);
                model.NewPassword = "AnotherPass1!";
                model.ConfirmPassword = model.NewPassword;
                Assert.That(model.ConfirmCommand.CanExecute(null), Is.False);
                model.ConfirmCommand.Execute(null);
                client.Received(1).ExecuteAsync(Arg.Any<AccountCredentialOperation>(),
                    Arg.Any<AccountCredentialSubmission>());
            }
        }
    }
}
