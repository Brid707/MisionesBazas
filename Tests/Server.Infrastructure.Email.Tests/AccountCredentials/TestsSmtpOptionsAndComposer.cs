using System;
using System.IO;
using System.Net.Mail;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using Application.Models;
using Infrastructure.Email;
using NSubstitute;
using NUnit.Framework;
using TestSupport;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Server.Infrastructure.Email.Tests.AccountCredentials
{
    [TestFixture]
    public sealed class TestsSmtpOptionsAndComposer
    {
        private const string SmtpConfigFileName = "smtp.config";
        private const string SmtpSecretFileName = "smtp-secret.bin";
        private const string SenderEmail = "noreply@example.com";
        private const string RecipientEmail = "player@example.com";
        private const string AppPassword = "local-app-password-123";
        private const string VerificationCode = "482913";
        private const string SpanishCulture = "es-MX";
        private const string EnglishCulture = "en-US";
        private const string ValidXmlConfig =
            "<smtp username=\"noreply@example.com\" senderAddress=\"noreply@example.com\" />";
        private const string InvalidRootXmlConfig = "<config />";
        private const string FailureDetail = "Simulated SMTP error";

        private const byte RegistrationPurpose = 1;
        private const byte PasswordRecoveryPurpose = 2;
        private const int OversizedSecretLength = 5000;
        private const int WaitSeconds = 5;

        private string _tempDirectory;

        [SetUp]
        public void SetUp()
        {
            _tempDirectory = Path.Combine(Path.GetTempPath(), "TTM_SmtpTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempDirectory);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_tempDirectory))
            {
                Directory.Delete(_tempDirectory, true);
            }
        }

        [Test]
        public void SmtpDeliveryOptionsLoad_ValidConfigAndProtectedSecret_LoadsConfiguredCredentials()
        {
            File.WriteAllText(Path.Combine(_tempDirectory, SmtpConfigFileName), ValidXmlConfig);
            byte[] protectedSecret = ProtectedData.Protect(
                Encoding.UTF8.GetBytes(AppPassword), null, DataProtectionScope.CurrentUser);
            File.WriteAllBytes(Path.Combine(_tempDirectory, SmtpSecretFileName), protectedSecret);

            SmtpDeliveryOptions options = SmtpDeliveryOptions.Load(_tempDirectory);
            bool areOptionsLoaded = options.IsConfigured &&
                options.Username == SenderEmail &&
                options.SenderAddress == SenderEmail &&
                options.ApplicationPassword == AppPassword;

            Assert.That(areOptionsLoaded, Is.True);
        }

        [Test]
        public void SmtpDeliveryOptionsLoad_MissingFiles_ReturnsUnconfiguredOptions()
        {
            SmtpDeliveryOptions options = SmtpDeliveryOptions.Load(_tempDirectory);

            Assert.That(options.IsConfigured, Is.False);
        }

        [Test]
        public void SmtpDeliveryOptionsLoad_InvalidRootElement_ThrowsFormatException()
        {
            File.WriteAllText(Path.Combine(_tempDirectory, SmtpConfigFileName), InvalidRootXmlConfig);
            File.WriteAllBytes(Path.Combine(_tempDirectory, SmtpSecretFileName), new byte[] { RegistrationPurpose });

            FormatException failure = ExceptionCapture.Capture<FormatException>(
                () => SmtpDeliveryOptions.Load(_tempDirectory));

            Assert.That(failure, Is.Not.Null);
        }

        [Test]
        public void SmtpDeliveryOptionsLoad_OversizedSecretFile_ThrowsFormatException()
        {
            File.WriteAllText(Path.Combine(_tempDirectory, SmtpConfigFileName), ValidXmlConfig);
            File.WriteAllBytes(Path.Combine(_tempDirectory, SmtpSecretFileName), new byte[OversizedSecretLength]);

            FormatException failure = ExceptionCapture.Capture<FormatException>(
                () => SmtpDeliveryOptions.Load(_tempDirectory));

            Assert.That(failure, Is.Not.Null);
        }

        [TestCase(RegistrationPurpose, SpanishCulture)]
        [TestCase(RegistrationPurpose, EnglishCulture)]
        [TestCase(PasswordRecoveryPurpose, SpanishCulture)]
        [TestCase(PasswordRecoveryPurpose, EnglishCulture)]
        public void TransactionalEmailComposer_Compose_ProducesMessageContainingVerificationCode(
            byte purpose, string cultureName)
        {
            TransactionalEmailMessage message = new TransactionalEmailMessage
            {
                RecipientAddress = RecipientEmail,
                EmailCultureName = cultureName,
                Purpose = purpose,
                VerificationCode = VerificationCode
            };

            Type composerType = typeof(SmtpDeliveryOptions).Assembly
                .GetType("Infrastructure.Email.TransactionalEmailComposer", true);
            MethodInfo composeMethod = composerType.GetMethod("Compose", BindingFlags.Static | BindingFlags.NonPublic);
            object[] composeArguments = { message, SenderEmail };
            using (MailMessage composed = (MailMessage)composeMethod.Invoke(null, composeArguments))
            {
                bool isValid = !string.IsNullOrWhiteSpace(composed.Subject) &&
                    composed.Body.Contains(VerificationCode) &&
                    !composed.IsBodyHtml;

                Assert.That(isValid, Is.True);
            }
        }

        [Test]
        public void SmtpTransactionalEmailSender_FormatExceptionDuringSend_LogsWarning()
        {
            bool hasLoggedWarning = HasLoggedWarningForSendFailure(new FormatException(FailureDetail));

            Assert.That(hasLoggedWarning, Is.True);
        }

        [Test]
        public void SmtpTransactionalEmailSender_InvalidOperationExceptionDuringSend_LogsWarning()
        {
            bool hasLoggedWarning = HasLoggedWarningForSendFailure(new InvalidOperationException(FailureDetail));

            Assert.That(hasLoggedWarning, Is.True);
        }

        [Test]
        public void SmtpTransactionalEmailSender_SmtpExceptionDuringSend_LogsWarning()
        {
            bool hasLoggedWarning = HasLoggedWarningForSendFailure(new SmtpException(FailureDetail));

            Assert.That(hasLoggedWarning, Is.True);
        }

        private bool HasLoggedWarningForSendFailure(Exception failure)
        {
            File.WriteAllText(Path.Combine(_tempDirectory, SmtpConfigFileName), ValidXmlConfig);
            byte[] protectedSecret = ProtectedData.Protect(
                Encoding.UTF8.GetBytes(AppPassword), null, DataProtectionScope.CurrentUser);
            File.WriteAllBytes(Path.Combine(_tempDirectory, SmtpSecretFileName), protectedSecret);
            SmtpDeliveryOptions options = SmtpDeliveryOptions.Load(_tempDirectory);
            ILoggerService logger = Substitute.For<ILoggerService>();
            ManualResetEventSlim warned = new ManualResetEventSlim(false);
            logger.When(item => item.Warning(Arg.Any<string>(), Arg.Any<object[]>())).Do(_ => warned.Set());
            logger.When(item => item.Warning(Arg.Any<string>())).Do(_ => warned.Set());

            Action<TransactionalEmailMessage> submit = _ => throw failure;
            using (SmtpTransactionalEmailSender sender = (SmtpTransactionalEmailSender)Activator.CreateInstance(
                typeof(SmtpTransactionalEmailSender),
                BindingFlags.Instance | BindingFlags.NonPublic,
                null,
                new object[] { options, logger, submit },
                null))
            {
                sender.HasEnqueued(new TransactionalEmailMessage
                {
                    RecipientAddress = RecipientEmail,
                    EmailCultureName = EnglishCulture,
                    Purpose = RegistrationPurpose,
                    VerificationCode = VerificationCode,
                    ShouldSuppressDelivery = false
                });

                return warned.Wait(TimeSpan.FromSeconds(WaitSeconds));
            }
        }
    }
}
