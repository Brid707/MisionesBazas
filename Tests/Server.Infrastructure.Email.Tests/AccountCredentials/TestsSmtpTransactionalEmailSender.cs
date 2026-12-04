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
        [TestCase(SmtpStatusCode.GeneralFailure)]
        [TestCase(SmtpStatusCode.MailboxUnavailable)]
        [TestCase(SmtpStatusCode.ClientNotPermitted)]
        public async Task TryEnqueue_SmtpFailure_AcceptsFirstMessageAsync(SmtpStatusCode status)
        {
            DeliveryScenario scenario = CreateScenario(status, false);

            await ProcessQueuedMessagesAsync(scenario);

            Assert.That(scenario.IsFirstMessageQueued, Is.True);
        }

        [TestCase(SmtpStatusCode.GeneralFailure)]
        [TestCase(SmtpStatusCode.MailboxUnavailable)]
        [TestCase(SmtpStatusCode.ClientNotPermitted)]
        public async Task TryEnqueue_SmtpFailure_AcceptsSubsequentMessageAsync(SmtpStatusCode status)
        {
            DeliveryScenario scenario = CreateScenario(status, false);

            await ProcessQueuedMessagesAsync(scenario);

            Assert.That(scenario.IsSecondMessageQueued, Is.True);
        }

        [TestCase(SmtpStatusCode.GeneralFailure)]
        [TestCase(SmtpStatusCode.MailboxUnavailable)]
        [TestCase(SmtpStatusCode.ClientNotPermitted)]
        public async Task TryEnqueue_SmtpFailure_CompletesWorkerAsync(SmtpStatusCode status)
        {
            DeliveryScenario scenario = CreateScenario(status, false);

            await ProcessQueuedMessagesAsync(scenario);

            Assert.That(scenario.HasWorkerCompleted, Is.True);
        }

        [TestCase(SmtpStatusCode.GeneralFailure)]
        [TestCase(SmtpStatusCode.MailboxUnavailable)]
        [TestCase(SmtpStatusCode.ClientNotPermitted)]
        public async Task TryEnqueue_SmtpFailure_AttemptsBothMessagesAsync(SmtpStatusCode status)
        {
            DeliveryScenario scenario = CreateScenario(status, false);

            await ProcessQueuedMessagesAsync(scenario);

            Assert.That(scenario.AttemptCount, Is.EqualTo(2));
        }

        [TestCase(SmtpStatusCode.GeneralFailure)]
        [TestCase(SmtpStatusCode.MailboxUnavailable)]
        [TestCase(SmtpStatusCode.ClientNotPermitted)]
        public async Task TryEnqueue_SmtpFailure_RecordsFailureWithoutStoppingWorkerAsync(SmtpStatusCode status)
        {
            DeliveryScenario scenario = CreateScenario(status, false);

            await ProcessQueuedMessagesAsync(scenario);

            Assert.That(scenario.Logger.ReceivedCalls().Count(), Is.EqualTo(2));
        }

        [TestCase(SmtpStatusCode.GeneralFailure)]
        [TestCase(SmtpStatusCode.MailboxUnavailable)]
        [TestCase(SmtpStatusCode.ClientNotPermitted)]
        public async Task TryEnqueue_SmtpFailure_DoesNotLogRecipientAsync(SmtpStatusCode status)
        {
            DeliveryScenario scenario = CreateScenario(status, false);

            await ProcessQueuedMessagesAsync(scenario);

            Assert.That(GetDiagnostic(scenario.Logger), Does.Not.Contain("sensitive@example.com"));
        }

        [TestCase(SmtpStatusCode.GeneralFailure)]
        [TestCase(SmtpStatusCode.MailboxUnavailable)]
        [TestCase(SmtpStatusCode.ClientNotPermitted)]
        public async Task TryEnqueue_SmtpFailure_DoesNotLogVerificationCodeAsync(SmtpStatusCode status)
        {
            DeliveryScenario scenario = CreateScenario(status, false);

            await ProcessQueuedMessagesAsync(scenario);

            Assert.That(GetDiagnostic(scenario.Logger), Does.Not.Contain("123456"));
        }

        [Test]
        public async Task TryEnqueue_SuppressedRequest_AcceptsSuppressedMessageAsync()
        {
            DeliveryScenario scenario = CreateScenario(SmtpStatusCode.GeneralFailure, true);

            await ProcessQueuedMessagesAsync(scenario);

            Assert.That(scenario.IsFirstMessageQueued, Is.True);
        }

        [Test]
        public async Task TryEnqueue_SuppressedRequest_CompletesWorkerAsync()
        {
            DeliveryScenario scenario = CreateScenario(SmtpStatusCode.GeneralFailure, true);

            await ProcessQueuedMessagesAsync(scenario);

            Assert.That(scenario.HasWorkerCompleted, Is.True);
        }

        [Test]
        public async Task TryEnqueue_SuppressedRequest_DoesNotSendEmailAsync()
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
                RecipientAddress = "sensitive@example.com",
                VerificationCode = "123456",
                EmailCultureName = "en-US"
            };
        }

        private static SmtpTransactionalEmailSender CreateSender(ILoggerService logger,
            Action<TransactionalEmailMessage> submit)
        {
            var options = new SmtpDeliveryOptions();
            foreach (string property in new[]
            {
                "Username",
                "SenderAddress",
                "ApplicationPassword"
            })
            {
                typeof(SmtpDeliveryOptions).GetProperty(property).SetValue(options, "fixture", null);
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
            scenario.Sender = CreateSender(scenario.Logger, _ =>
            {
                if (++scenario.AttemptCount == 1)
                {
                    throw new SmtpException(status, "sensitive@example.com 123456");
                }
            });
            return scenario;
        }

        private static async Task ProcessQueuedMessagesAsync(DeliveryScenario scenario)
        {
            scenario.IsFirstMessageQueued = scenario.Sender.TryEnqueue(CreateMessage(scenario.ShouldSuppressDelivery));
            if (!scenario.ShouldSuppressDelivery)
            {
                scenario.IsSecondMessageQueued = scenario.Sender.TryEnqueue(CreateMessage(false));
            }

            scenario.Sender.Dispose();
            Task worker = (Task)typeof(SmtpTransactionalEmailSender).GetField("_worker",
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
            public int AttemptCount;
            public ILoggerService Logger { get; set; }
            public SmtpTransactionalEmailSender Sender { get; set; }
            public bool ShouldSuppressDelivery { get; set; }
            public bool IsFirstMessageQueued { get; set; }
            public bool IsSecondMessageQueued { get; set; }
            public bool HasWorkerCompleted { get; set; }
        }
    }
}
