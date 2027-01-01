using System;
using System.Configuration;
using System.Linq;
using System.Security;
using System.Security.Cryptography;
using System.ServiceModel;
using System.Threading;
using System.Threading.Tasks;

using Model.AccountCredentialService;
using Model.Services;
using NSubstitute;
using NUnit.Framework;
using TestSupport;
using TrickTakingMissions.Logging.Abstractions.Ports;
using AccountCredentialSubmission = Model.Services.AccountCredentialSubmission;
using WireSubmission = Model.AccountCredentialService.AccountCredentialSubmission;

namespace Client.Model.Tests.Account
{
    [TestFixture]
    [Timeout(5000)]
    public sealed class TestsRegistrationTransportFailures
    {
        private IAccountCredentialService _service;
        private IClientChannel _channel;
        private ILoggerService _logger;

        [SetUp]
        public void SetUp()
        {
            _service = Substitute.For<IAccountCredentialService, IClientChannel>();
            _channel = (IClientChannel)_service;
            _channel.State.Returns(CommunicationState.Opened);
            _logger = Substitute.For<ILoggerService>();
        }

        [TestCase("Timeout")]
        [TestCase("Communication")]
        public async Task ExecuteAsync_RegistrationReplyLost_ReturnsUnconfirmedAsync(string failureName)
        {
            _service.RegisterPendingAccount(Arg.Any<WireSubmission>())
                .Returns(callInfo => FailSubmittedRequest(failureName));
            var client = new AccountCredentialClient(_logger, request => _service);

            AccountCredentialResult notice = await client.ExecuteAsync(
                AccountCredentialOperation.RegisterPendingAccount,
                new AccountCredentialSubmission());

            Assert.That(notice.Status, Is.EqualTo(AccountCredentialClientStatus.RegistrationUnconfirmed));
        }

        [Test]
        public async Task ExecuteAsync_OpeningTimesOut_ReturnsConnectionTimeoutAsync()
        {
            _channel.When(channel => channel.Open()).Do(callInfo => throw new TimeoutException());
            var client = new AccountCredentialClient(_logger, request => _service);

            AccountCredentialResult notice = await client.ExecuteAsync(
                AccountCredentialOperation.RegisterPendingAccount,
                new AccountCredentialSubmission());

            Assert.That(notice.Status, Is.EqualTo(AccountCredentialClientStatus.ConnectionTimeout));
        }

        [TestCase("Uri")]
        [TestCase("Security")]
        [TestCase("Cryptography")]
        [TestCase("Configuration")]
        public async Task ExecuteAsync_LocalConfigurationFails_ReturnsConfigurationFeedbackAsync(string failureName)
        {
            var client = new AccountCredentialClient(_logger, request => FailConfiguration(failureName));

            AccountCredentialResult notice = await client.ExecuteAsync(
                AccountCredentialOperation.RegisterPendingAccount,
                new AccountCredentialSubmission());

            Assert.That(notice.Status, Is.EqualTo(AccountCredentialClientStatus.ClientConfigurationInvalid));
        }

        [TestCase(AccountCredentialOperation.ResetPassword)]
        [TestCase(AccountCredentialOperation.ChangeOwnPassword)]
        public async Task ExecuteAsync_PasswordReplyLost_PreservesUnconfirmedStatusAsync(
            AccountCredentialOperation operation)
        {
            _service.ResetPassword(Arg.Any<WireSubmission>())
                .Returns(callInfo => throw new TimeoutException());
            _service.ChangeOwnPassword(Arg.Any<WireSubmission>())
                .Returns(callInfo => throw new CommunicationException());
            var client = new AccountCredentialClient(_logger, request => _service);

            AccountCredentialResult notice = await client.ExecuteAsync(operation, new AccountCredentialSubmission());

            Assert.That(notice.Status, Is.EqualTo(AccountCredentialClientStatus.PasswordUpdateUnconfirmed));
        }

        [Test]
        public async Task ExecuteAsync_RecoveryTimesOut_PreservesConnectionFeedbackAsync()
        {
            _service.RequestPasswordRecovery(Arg.Any<WireSubmission>())
                .Returns(callInfo => throw new TimeoutException());
            var client = new AccountCredentialClient(_logger, request => _service);

            AccountCredentialResult notice = await client.ExecuteAsync(
                AccountCredentialOperation.RequestPasswordRecovery,
                new AccountCredentialSubmission());

            Assert.That(notice.Status, Is.EqualTo(AccountCredentialClientStatus.ConnectionTimeout));
        }

        [Test]
        public async Task ExecuteAsync_RequestCanceledBeforeStart_DoesNotCreateChannelAsync()
        {
            int creationCount = 0;
            var client = new AccountCredentialClient(_logger, request =>
            {
                creationCount++;
                return _service;
            });
            using (var cancellation = new CancellationTokenSource())
            {
                cancellation.Cancel();

                await ExceptionCapture.CaptureAsync<OperationCanceledException>(() => client.ExecuteAsync(
                    AccountCredentialOperation.RegisterPendingAccount, new AccountCredentialSubmission(),
                    cancellation.Token));

                Assert.That(creationCount, Is.Zero);
            }
        }

        [Test]
        public async Task ExecuteAsync_RegistrationCanceledInFlight_AbortsChannelAsync()
        {
            using (var releaseRequest = new ManualResetEvent(false))
            using (var cancellation = new CancellationTokenSource())
            {
                int abortCount = 0;
                var submitted = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                _channel.When(channel => channel.Abort()).Do(callInfo =>
                {
                    abortCount++;
                    releaseRequest.Set();
                });
                _service.RegisterPendingAccount(Arg.Any<WireSubmission>()).Returns(callInfo =>
                {
                    submitted.TrySetResult(true);
                    releaseRequest.WaitOne(TimeSpan.FromSeconds(2));
                    throw new CommunicationObjectAbortedException();
                });
                var client = new AccountCredentialClient(_logger, request => _service);
                Task<AccountCredentialResult> operation = client.ExecuteAsync(
                    AccountCredentialOperation.RegisterPendingAccount, new AccountCredentialSubmission(),
                    cancellation.Token);
                await submitted.Task;

                cancellation.Cancel();
                await ExceptionCapture.CaptureAsync<OperationCanceledException>(
                    () => operation);

                Assert.That(abortCount, Is.EqualTo(1));
            }
        }

        [Test]
        public async Task ExecuteAsync_RegistrationReplyLost_DoesNotResendAsync()
        {
            _service.RegisterPendingAccount(Arg.Any<WireSubmission>())
                .Returns(callInfo => throw new TimeoutException());
            var client = new AccountCredentialClient(_logger, request => _service);

            await client.ExecuteAsync(AccountCredentialOperation.RegisterPendingAccount,
                new AccountCredentialSubmission());

            Assert.That(_service.ReceivedCalls().Count(call => call.GetMethodInfo().Name ==
                nameof(IAccountCredentialService.RegisterPendingAccount)), Is.EqualTo(1));
        }

        [TestCase("Timeout")]
        [TestCase("Communication")]
        public async Task ExecuteAsync_VerificationReplyLost_ReturnsUnconfirmedAsync(string failureName)
        {
            _service.ConfirmRegistrationEmail(Arg.Any<WireSubmission>())
                .Returns(callInfo => FailSubmittedRequest(failureName));
            var client = new AccountCredentialClient(_logger, request => _service);

            AccountCredentialResult notice = await client.ExecuteAsync(
                AccountCredentialOperation.ConfirmRegistrationEmail, new AccountCredentialSubmission());

            Assert.That(notice.Status, Is.EqualTo(AccountCredentialClientStatus.EmailVerificationUnconfirmed));
        }

        [Test]
        public async Task ExecuteAsync_VerificationOpeningTimesOut_ReturnsConnectionTimeoutAsync()
        {
            _channel.When(channel => channel.Open()).Do(callInfo => throw new TimeoutException());
            var client = new AccountCredentialClient(_logger, request => _service);

            AccountCredentialResult notice = await client.ExecuteAsync(
                AccountCredentialOperation.ConfirmRegistrationEmail, new AccountCredentialSubmission());

            Assert.That(notice.Status, Is.EqualTo(AccountCredentialClientStatus.ConnectionTimeout));
        }

        [Test]
        public async Task ExecuteAsync_VerificationNoticeMissing_ReturnsUnconfirmedAsync()
        {
            _service.ConfirmRegistrationEmail(Arg.Any<WireSubmission>()).Returns((AccountCredentialNotice)null);
            var client = new AccountCredentialClient(_logger, request => _service);

            AccountCredentialResult notice = await client.ExecuteAsync(
                AccountCredentialOperation.ConfirmRegistrationEmail, new AccountCredentialSubmission());

            Assert.That(notice.Status, Is.EqualTo(AccountCredentialClientStatus.EmailVerificationUnconfirmed));
        }

        [Test]
        public async Task ExecuteAsync_VerificationReplyLost_DoesNotRepeatConfirmationAsync()
        {
            _service.ConfirmRegistrationEmail(Arg.Any<WireSubmission>())
                .Returns(callInfo => throw new TimeoutException());
            var client = new AccountCredentialClient(_logger, request => _service);

            await client.ExecuteAsync(AccountCredentialOperation.ConfirmRegistrationEmail,
                new AccountCredentialSubmission());

            Assert.That(_service.ReceivedCalls().Count(call => call.GetMethodInfo().Name ==
                nameof(IAccountCredentialService.ConfirmRegistrationEmail)), Is.EqualTo(1));
        }

        [TestCase(AccountCredentialOperation.ResetPassword)]
        [TestCase(AccountCredentialOperation.ChangeOwnPassword)]
        public async Task ExecuteAsync_PasswordNoticeMissing_ReturnsUnconfirmedAsync(
            AccountCredentialOperation operation)
        {
            _service.ResetPassword(Arg.Any<WireSubmission>()).Returns((AccountCredentialNotice)null);
            _service.ChangeOwnPassword(Arg.Any<WireSubmission>()).Returns((AccountCredentialNotice)null);
            var client = new AccountCredentialClient(_logger, request => _service);

            AccountCredentialResult notice = await client.ExecuteAsync(operation, new AccountCredentialSubmission());

            Assert.That(notice.Status, Is.EqualTo(AccountCredentialClientStatus.PasswordUpdateUnconfirmed));
        }

        [Test]
        public async Task ExecuteAsync_UnsupportedResetNotice_ReturnsUnconfirmedAsync()
        {
            _service.ResetPassword(Arg.Any<WireSubmission>()).Returns(new AccountCredentialNotice
            {
                Status = (AccountCredentialStatus)int.MaxValue
            });
            var client = new AccountCredentialClient(_logger, request => _service);

            AccountCredentialResult notice = await client.ExecuteAsync(AccountCredentialOperation.ResetPassword,
                new AccountCredentialSubmission());

            Assert.That(notice.Status, Is.EqualTo(AccountCredentialClientStatus.PasswordUpdateUnconfirmed));
        }

        private static AccountCredentialNotice FailSubmittedRequest(string failureName)
        {
            if (failureName == "Timeout")
            {
                throw new TimeoutException();
            }
            throw new CommunicationException();
        }

        private static IAccountCredentialService FailConfiguration(string failureName)
        {
            switch (failureName)
            {
                case "Uri":
                    throw new UriFormatException();
                case "Security":
                    throw new SecurityException();
                case "Cryptography":
                    throw new CryptographicException();
                default:
                    throw new ConfigurationErrorsException();
            }
        }
    }
}
