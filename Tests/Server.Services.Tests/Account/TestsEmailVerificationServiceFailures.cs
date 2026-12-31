using System;

using Application.Models;
using Application.Ports;
using NSubstitute;
using NUnit.Framework;
using Services.DataContracts;
using Services.Services;
using TrickTakingMissions.Logging.Abstractions.Ports;
using WireStatus = Services.DataContracts.AccountCredentialStatus;

namespace Server.Services.Tests.Account
{
    [TestFixture]
    public sealed class TestsEmailVerificationServiceFailures
    {
        [TestCase(true, "Storage")]
        [TestCase(true, "Cryptography")]
        [TestCase(true, "Timeout")]
        [TestCase(false, "Storage")]
        [TestCase(false, "Cryptography")]
        [TestCase(false, "Timeout")]
        public void VerifyEmail_InfrastructureFails_ReturnsSanitizedStatus(bool isConfirmation, string failureName)
        {
            IAccountCredentialUseCase useCase = Substitute.For<IAccountCredentialUseCase>();
            useCase.ConfirmCode(Arg.Any<AccountCredentialRequest>(), true)
                .Returns(callInfo => FailOperation(failureName));
            useCase.ResendCode(Arg.Any<AccountCredentialRequest>(), Arg.Any<string>(), true)
                .Returns(callInfo => FailOperation(failureName));
            var service = new AccountCredentialService(useCase, Substitute.For<ILoggerService>());
            var submission = new AccountCredentialSubmission();

            AccountCredentialNotice notice = isConfirmation
                ? service.ConfirmRegistrationEmail(submission)
                : service.ResendRegistrationCode(submission);

            Assert.That(notice.Status, Is.EqualTo(WireStatus.Unavailable));
        }

        private static AccountCredentialOutcome FailOperation(string failureName)
        {
            switch (failureName)
            {
                case "Storage":
                    throw new AccountCredentialStorageException();
                case "Cryptography":
                    throw new AccountCredentialCryptographyException();
                default:
                    throw new TimeoutException();
            }
        }
    }
}
