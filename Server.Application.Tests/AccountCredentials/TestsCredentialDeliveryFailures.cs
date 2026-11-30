using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Application.Models;
using Application.Ports;
using Application.UseCases;
using Infrastructure.Email;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Server.Application.Tests.AccountCredentials
{
    [TestFixture]
    public sealed class TestsCredentialDeliveryFailures
    {
        [TestCase(true, true, true)]
        [TestCase(true, false, true)]
        [TestCase(false, true, true)]
        [TestCase(false, false, true)]
        [TestCase(true, true, false)]
        [TestCase(true, false, false)]
        [TestCase(false, true, false)]
        [TestCase(false, false, false)]
        public void RequestCode_QueueAdmission_IsIndependentOfAccount(bool accepted, bool accountExists,
            bool isRegistration)
        {
            var repository = Substitute.For<IAccountCredentialRepository>();
            repository.FindEligibleAccountUserId("player@example.com", isRegistration).Returns(accountExists ? 7 : (int?)null);
            var cryptography = Substitute.For<IAccountCredentialCryptography>();
            cryptography.GenerateVerificationCode().Returns("123456");
            cryptography.ComputeDigest(Arg.Any<string>()).Returns(new byte[] { 1 });
            var store = new MemoryAccountCredentialChallengeStore();
            var sender = Substitute.For<ITransactionalEmailSender>();
            sender.IsConfigured.Returns(true);
            sender.TryEnqueue(Arg.Any<TransactionalEmailMessage>()).Returns(accepted);
            var coordinator = new AccountCredentialCoordinator(new AccountCredentialDependencies
            {
                Repository = repository,
                Cryptography = cryptography,
                Challenges = store
            }, sender);
            var request = new AccountCredentialRequest { Email = "player@example.com", EmailCultureName = "en-US" };
            AccountCredentialOutcome outcome = isRegistration
                ? coordinator.RequestRegistrationVerification(request, "origin")
                : coordinator.RequestRecovery(request, "origin");
            Assert.That(outcome.Status, Is.EqualTo(accepted ? "ChallengeIssued" : "Unavailable"));
            sender.Received(1).TryEnqueue(Arg.Is<TransactionalEmailMessage>(message =>
                message.SuppressDelivery == !accountExists));
            if (!accepted)
            {
                Assert.That(outcome.ChallengeId, Is.EqualTo(Guid.Empty));
            }
        }

        [TestCase(System.Net.Mail.SmtpStatusCode.GeneralFailure)]
        [TestCase(System.Net.Mail.SmtpStatusCode.MailboxUnavailable)]
        [TestCase(System.Net.Mail.SmtpStatusCode.ClientNotPermitted)]
        public void SmtpFailure_WorkerContinues_WithoutLoggingSensitiveData(System.Net.Mail.SmtpStatusCode status)
        {
            var logger = Substitute.For<ILoggerService>();
            int attempts = 0;
            Action<TransactionalEmailMessage> submit = message =>
                FailFirstSubmission(ref attempts, status);
            SmtpTransactionalEmailSender sender = CreateSender(logger, submit);
            Assert.That(sender.TryEnqueue(CreateMessage(false)), Is.True);
            Assert.That(sender.TryEnqueue(CreateMessage(false)), Is.True);
            sender.Dispose();
            Assert.That(WaitForWorker(sender), Is.True);
            Assert.That(attempts, Is.EqualTo(2), "A failed email must not stop subsequent submissions.");
            Assert.That(logger.ReceivedCalls().Count(), Is.EqualTo(2));
            string diagnostic = string.Join(" ", logger.ReceivedCalls().SelectMany(call => call.GetArguments())
                .Select(argument => argument?.ToString()));
            Assert.That(diagnostic, Does.Not.Contain("sensitive@example.com"));
            Assert.That(diagnostic, Does.Not.Contain("123456"));
        }

        [Test]
        public void SuppressedRequest_UsesQueue_WithoutSubmittingEmail()
        {
            int submissions = 0;
            SmtpTransactionalEmailSender sender = CreateSender(Substitute.For<ILoggerService>(),
                _ => System.Threading.Interlocked.Increment(ref submissions));
            Assert.That(sender.TryEnqueue(CreateMessage(true)), Is.True);
            sender.Dispose();
            Assert.That(WaitForWorker(sender), Is.True);
            Assert.That(submissions, Is.Zero);
        }

        private static void FailFirstSubmission(ref int attempts, System.Net.Mail.SmtpStatusCode status)
        {
            if (++attempts == 1)
            {
                throw new System.Net.Mail.SmtpException(status, "sensitive@example.com 123456");
            }
        }

        private static TransactionalEmailMessage CreateMessage(bool suppressDelivery)
        {
            return new TransactionalEmailMessage
            {
                SuppressDelivery = suppressDelivery,
                RecipientAddress = "sensitive@example.com",
                VerificationCode = "123456",
                EmailCultureName = "en-US"
            };
        }

        private static SmtpTransactionalEmailSender CreateSender(ILoggerService logger,
            Action<TransactionalEmailMessage> submit)
        {
            var options = new SmtpDeliveryOptions();
            foreach (string property in new[] { "Username", "SenderAddress", "ApplicationPassword" })
            {
                typeof(SmtpDeliveryOptions).GetProperty(property).SetValue(options, "fixture", null);
            }
            return (SmtpTransactionalEmailSender)Activator.CreateInstance(typeof(SmtpTransactionalEmailSender),
                BindingFlags.Instance | BindingFlags.NonPublic, null, new object[] { options, logger, submit }, null);
        }

        private static bool WaitForWorker(SmtpTransactionalEmailSender sender)
        {
            var worker = (System.Threading.Tasks.Task)typeof(SmtpTransactionalEmailSender)
                .GetField("_worker", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(sender);
            return worker.Wait(5000);
        }

        [Test]
        public void ServerStartup_CorruptChallengeSecret_ExitsWithFailureCode()
        {
            string localDirectory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            string configuration = Path.Combine(localDirectory, "MisionesBazas", "Server", "Configuration");
            Directory.CreateDirectory(configuration);
            string secretPath = Path.Combine(configuration, "account-challenge-secret.bin");
            File.WriteAllBytes(secretPath, new byte[] { 1 });
            try
            {
                string executable = Assembly.Load("Host").Location;
                var startup = new System.Diagnostics.ProcessStartInfo(executable)
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    WorkingDirectory = Path.GetDirectoryName(executable)
                };
                startup.EnvironmentVariables["LOCALAPPDATA"] = localDirectory;
                using (System.Diagnostics.Process process = System.Diagnostics.Process.Start(startup))
                {
                    bool exited = process.WaitForExit(15000);
                    if (!exited)
                    {
                        process.Kill();
                    }
                    Assert.That(exited, Is.True, "Startup must not wait for console input after a secret failure.");
                    Assert.That(process.ExitCode, Is.EqualTo(1));
                }
            }
            finally
            {
                File.Delete(secretPath);
                Directory.Delete(configuration);
                Directory.Delete(Path.GetDirectoryName(configuration));
                Directory.Delete(Path.Combine(localDirectory, "MisionesBazas"));
                Directory.Delete(localDirectory);
            }
        }

        [Test]
        public void CreateCredentialHost_UnreadableSecret_FailsWithoutOpeningEndpoint()
        {
            string directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                File.WriteAllBytes(Path.Combine(directory, "account-challenge-secret.bin"), new byte[] { 1 });
                var loggerFactory = Substitute.For<ILoggerFactory>();
                loggerFactory.CreateLogger(Arg.Any<Type>()).Returns(Substitute.For<ILoggerService>());
                Type hosting = Assembly.Load("Host").GetType("Host.AccountCredentialHosting", true);
                MethodInfo create = hosting.GetMethod("Create", BindingFlags.Static | BindingFlags.NonPublic,
                    null, new[] { typeof(IAccountAccessPolicy), typeof(ILoggerFactory), typeof(string) }, null);
                TargetInvocationException failure = Assert.Throws<TargetInvocationException>(() =>
                    create.Invoke(null, new object[] { Substitute.For<IAccountAccessPolicy>(), loggerFactory, directory }));
                Assert.That(failure.InnerException, Is.TypeOf<System.Security.Cryptography.CryptographicException>());
            }
            finally
            {
                File.Delete(Path.Combine(directory, "account-challenge-secret.bin"));
                Directory.Delete(directory);
            }
        }
    }
}
