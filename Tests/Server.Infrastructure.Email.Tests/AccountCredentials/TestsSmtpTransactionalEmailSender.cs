using System;
using System.Linq;
using System.Net.Mail;
using System.Reflection;
using System.Threading.Tasks;
using Application.Models;
using Application.Ports;
using Application.UseCases;
using Infrastructure.Email;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Server.Infrastructure.Email.Tests
{
    [TestFixture]
    public sealed class TestsSmtpTransactionalEmailSender
    {
        private const int WorkerTimeoutMilliseconds = 5000;
        private const int FirstAttemptNumber = 1;
        private const int ExpectedAttemptCount = 2;
        private const int ExpectedLogEntryCount = 2;
        private const string SensitiveRecipientAddress = "sensitive@example.com";
        private const string SensitiveVerificationCode = "123456";
        private const string EnglishCulture = "en-US";
        private const string ConfiguredOptionValue = "fixture";
        private const string WorkerFieldName = "_worker";

        [TestCase(SmtpStatusCode.GeneralFailure)]
        [TestCase(SmtpStatusCode.MailboxUnavailable)]
        [TestCase(SmtpStatusCode.ClientNotPermitted)]
        public async Task HasEnqueued_SmtpFailure_QueuesFirstMessageAsync(SmtpStatusCode status)
        {
            DeliveryScenario scenario = CreateScenario(status, false);

            await ProcessQueuedMessagesAsync(scenario);

            Assert.That(scenario.IsFirstMessageQueued, Is.True);
        }

        [TestCase(SmtpStatusCode.GeneralFailure)]
        [TestCase(SmtpStatusCode.MailboxUnavailable)]
        [TestCase(SmtpStatusCode.ClientNotPermitted)]
        public async Task HasEnqueued_SmtpFailure_QueuesSubsequentMessageAsync(SmtpStatusCode status)
        {
            DeliveryScenario scenario = CreateScenario(status, false);

            await ProcessQueuedMessagesAsync(scenario);

            Assert.That(scenario.IsSecondMessageQueued, Is.True);
        }

        [TestCase(SmtpStatusCode.GeneralFailure)]
        [TestCase(SmtpStatusCode.MailboxUnavailable)]
        [TestCase(SmtpStatusCode.ClientNotPermitted)]
        public async Task HasEnqueued_SmtpFailure_CompletesWorkerAsync(SmtpStatusCode status)
        {
            DeliveryScenario scenario = CreateScenario(status, false);

            await ProcessQueuedMessagesAsync(scenario);

            Assert.That(scenario.HasWorkerCompleted, Is.True);
        }

        [TestCase(SmtpStatusCode.GeneralFailure)]
        [TestCase(SmtpStatusCode.MailboxUnavailable)]
        [TestCase(SmtpStatusCode.ClientNotPermitted)]
        public async Task HasEnqueued_SmtpFailure_AttemptsEveryDeliveryAsync(SmtpStatusCode status)
        {
            DeliveryScenario scenario = CreateScenario(status, false);

            await ProcessQueuedMessagesAsync(scenario);

            Assert.That(scenario.AttemptCount, Is.EqualTo(ExpectedAttemptCount));
        }

        [TestCase(SmtpStatusCode.GeneralFailure)]
        [TestCase(SmtpStatusCode.MailboxUnavailable)]
        [TestCase(SmtpStatusCode.ClientNotPermitted)]
        public async Task HasEnqueued_SmtpFailure_LogsExpectedEntriesAsync(SmtpStatusCode status)
        {
            DeliveryScenario scenario = CreateScenario(status, false);

            await ProcessQueuedMessagesAsync(scenario);

            Assert.That(scenario.Logger.ReceivedCalls().Count(), Is.EqualTo(ExpectedLogEntryCount));
        }

        [TestCase(SmtpStatusCode.GeneralFailure)]
        [TestCase(SmtpStatusCode.MailboxUnavailable)]
        [TestCase(SmtpStatusCode.ClientNotPermitted)]
        public async Task HasEnqueued_SmtpFailure_OmitsRecipientFromLogsAsync(SmtpStatusCode status)
        {
            DeliveryScenario scenario = CreateScenario(status, false);

            await ProcessQueuedMessagesAsync(scenario);
            string diagnostic = GetDiagnostic(scenario.Logger);

            Assert.That(diagnostic, Does.Not.Contain(SensitiveRecipientAddress));
        }

        [TestCase(SmtpStatusCode.GeneralFailure)]
        [TestCase(SmtpStatusCode.MailboxUnavailable)]
        [TestCase(SmtpStatusCode.ClientNotPermitted)]
        public async Task HasEnqueued_SmtpFailure_OmitsVerificationCodeFromLogsAsync(SmtpStatusCode status)
        {
            DeliveryScenario scenario = CreateScenario(status, false);

            await ProcessQueuedMessagesAsync(scenario);
            string diagnostic = GetDiagnostic(scenario.Logger);

            Assert.That(diagnostic, Does.Not.Contain(SensitiveVerificationCode));
        }

        [Test]
        public async Task HasEnqueued_SuppressedRequest_AcceptsMessageAsync()
        {
            DeliveryScenario scenario = CreateScenario(SmtpStatusCode.GeneralFailure, true);

            await ProcessQueuedMessagesAsync(scenario);

            Assert.That(scenario.IsFirstMessageQueued, Is.True);
        }

        [Test]
        public async Task HasEnqueued_SuppressedRequest_CompletesWorkerAsync()
        {
            DeliveryScenario scenario = CreateScenario(SmtpStatusCode.GeneralFailure, true);

            await ProcessQueuedMessagesAsync(scenario);

            Assert.That(scenario.HasWorkerCompleted, Is.True);
        }

        [Test]
        public async Task HasEnqueued_SuppressedRequest_DoesNotAttemptDeliveryAsync()
        {
            DeliveryScenario scenario = CreateScenario(SmtpStatusCode.GeneralFailure, true);

            await ProcessQueuedMessagesAsync(scenario);

            Assert.That(scenario.AttemptCount, Is.Zero);
        }

        private static TransactionalEmailMessage CreateMessage(bool shouldSuppressDelivery)
        {
            return new TransactionalEmailMessage
            {
                ShouldSuppressDelivery = shouldSuppressDelivery,
                RecipientAddress = SensitiveRecipientAddress,
                VerificationCode = SensitiveVerificationCode,
                EmailCultureName = EnglishCulture
            };
        }

        private static SmtpTransactionalEmailSender CreateSender(ILoggerService logger,
            Action<TransactionalEmailMessage> submit)
        {
            var options = new SmtpDeliveryOptions();
            foreach (string property in new[]
            {
                nameof(SmtpDeliveryOptions.Username),
                nameof(SmtpDeliveryOptions.SenderAddress),
                nameof(SmtpDeliveryOptions.ApplicationPassword)
            })
            {
                typeof(SmtpDeliveryOptions).GetProperty(property).SetValue(options, ConfiguredOptionValue, null);
            }

            return (SmtpTransactionalEmailSender)Activator.CreateInstance(typeof(SmtpTransactionalEmailSender),
                BindingFlags.Instance | BindingFlags.NonPublic, null, new object[] { options, logger, submit }, null);
        }

        private static DeliveryScenario CreateScenario(SmtpStatusCode status, bool shouldSuppressDelivery)
        {
            var scenario = new DeliveryScenario
            {
                Logger = Substitute.For<ILoggerService>(),
                ShouldSuppressDelivery = shouldSuppressDelivery
            };
            scenario.Sender = CreateSender(scenario.Logger, _ => SimulateFirstAttemptFailure(scenario, status));
            return scenario;
        }

        private static void SimulateFirstAttemptFailure(DeliveryScenario scenario, SmtpStatusCode status)
        {
            scenario.AttemptCount++;
            if (scenario.AttemptCount == FirstAttemptNumber)
            {
                throw new SmtpException(status, SensitiveRecipientAddress + " " + SensitiveVerificationCode);
            }
        }

        private static async Task ProcessQueuedMessagesAsync(DeliveryScenario scenario)
        {
            scenario.IsFirstMessageQueued = scenario.Sender.HasEnqueued(CreateMessage(scenario.ShouldSuppressDelivery));
            if (!scenario.ShouldSuppressDelivery)
            {
                scenario.IsSecondMessageQueued = scenario.Sender.HasEnqueued(CreateMessage(false));
            }

            scenario.Sender.Dispose();
            Task worker = (Task)typeof(SmtpTransactionalEmailSender).GetField(WorkerFieldName,
                BindingFlags.Instance | BindingFlags.NonPublic).GetValue(scenario.Sender);
            Task completedTask = await Task.WhenAny(worker, Task.Delay(WorkerTimeoutMilliseconds));
            scenario.HasWorkerCompleted = ReferenceEquals(completedTask, worker);
            if (scenario.HasWorkerCompleted)
            {
                await worker;
            }
        }

        private static string GetDiagnostic(ILoggerService logger)
        {
            return string.Join(" ",
                logger.ReceivedCalls().SelectMany(call => call.GetArguments()).Select(argument
                => argument?.ToString()));
        }

        private sealed class DeliveryScenario
        {
            public int AttemptCount { get; set; }

            public ILoggerService Logger { get; set; }

            public SmtpTransactionalEmailSender Sender { get; set; }

            public bool ShouldSuppressDelivery { get; set; }

            public bool IsFirstMessageQueued { get; set; }

            public bool IsSecondMessageQueued { get; set; }

            public bool HasWorkerCompleted { get; set; }
        }
    }
}
