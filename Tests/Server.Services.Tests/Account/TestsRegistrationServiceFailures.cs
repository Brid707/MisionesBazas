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
    public sealed class TestsRegistrationServiceFailures
    {
        [Test]
        public void RegisterPendingAccount_CryptographyFails_ReturnsUnavailable()
        {
            IAccountCredentialUseCase coordinator = Substitute.For<IAccountCredentialUseCase>();
            coordinator.RegisterPendingAccount(Arg.Any<AccountCredentialRequest>(), Arg.Any<string>())
                .Returns(callInfo => throw new AccountCredentialCryptographyException());
            var service = new AccountCredentialService(coordinator, Substitute.For<ILoggerService>());

            AccountCredentialNotice notice = service.RegisterPendingAccount(new AccountCredentialSubmission());

            Assert.That(notice.Status, Is.EqualTo(WireStatus.Unavailable));
        }

        [Test]
        public void RegisterPendingAccount_BlockedEmailStorageFails_ReturnsUnavailable()
        {
            IAccountCredentialUseCase coordinator = Substitute.For<IAccountCredentialUseCase>();
            coordinator.RegisterPendingAccount(Arg.Any<AccountCredentialRequest>(), Arg.Any<string>())
                .Returns(callInfo => throw new UserAccountStorageException());
            var service = new AccountCredentialService(coordinator, Substitute.For<ILoggerService>());

            AccountCredentialNotice notice = service.RegisterPendingAccount(new AccountCredentialSubmission());

            Assert.That(notice.Status, Is.EqualTo(WireStatus.Unavailable));
        }

        [Test]
        public void RegisterPendingAccount_ProgrammingDefect_IsNotReportedAsStorageFailure()
        {
            IAccountCredentialUseCase coordinator = Substitute.For<IAccountCredentialUseCase>();
            coordinator.RegisterPendingAccount(Arg.Any<AccountCredentialRequest>(), Arg.Any<string>())
                .Returns(callInfo => throw new InvalidOperationException());
            var service = new AccountCredentialService(coordinator, Substitute.For<ILoggerService>());

            TestDelegate operation = () => service.RegisterPendingAccount(new AccountCredentialSubmission());

            Assert.Throws<InvalidOperationException>(operation);
        }

        [Test]
        public void ChangeOwnPassword_AuthorizationStorageFails_ReturnsUnconfirmed()
        {
            IAccountCredentialUseCase coordinator = Substitute.For<IAccountCredentialUseCase>();
            coordinator.ChangeOwnPassword(Arg.Any<AccountCredentialRequest>())
                .Returns(callInfo => throw new ChatModerationPersistenceException());
            var service = new AccountCredentialService(coordinator, Substitute.For<ILoggerService>());

            AccountCredentialNotice notice = service.ChangeOwnPassword(new AccountCredentialSubmission());

            Assert.That(notice.Status, Is.EqualTo(WireStatus.PasswordUpdateUnconfirmed));
        }

        [Test]
        public void ResetPassword_CryptographyFails_PreservesUnconfirmedStatus()
        {
            IAccountCredentialUseCase coordinator = Substitute.For<IAccountCredentialUseCase>();
            coordinator.ResetPassword(Arg.Any<AccountCredentialRequest>())
                .Returns(callInfo => throw new AccountCredentialCryptographyException());
            var service = new AccountCredentialService(coordinator, Substitute.For<ILoggerService>());

            AccountCredentialNotice notice = service.ResetPassword(new AccountCredentialSubmission());

            Assert.That(notice.Status, Is.EqualTo(WireStatus.PasswordUpdateUnconfirmed));
        }
    }
}
