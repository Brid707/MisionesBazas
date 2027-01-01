using System;
using System.Configuration;
using System.Data.Entity.Core;
using System.Security;
using System.Security.Cryptography;

using Application.Models;
using NSubstitute;
using NUnit.Framework;
using Persistence.Repository;
using Persistence.Security;
using TestSupport;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Server.Persistence.Tests.Account
{
    [TestFixture]
    public sealed class TestsRegistrationStorageFailures
    {
        [Test]
        public void Execute_ConnectionConfigurationMissing_TranslatesStorageFailure()
        {
            var database = new AccountCredentialDatabase(Substitute.For<ILoggerService>(),
                () => throw new InvalidOperationException());

            TestDelegate operation = () => database.Execute(session => 1);

            Assert.Throws<AccountCredentialStorageException>(operation);
        }

        [Test]
        public void Execute_ConnectionConfigurationMalformed_TranslatesStorageFailure()
        {
            var database = new AccountCredentialDatabase(Substitute.For<ILoggerService>(),
                () => throw new ArgumentException());

            TestDelegate operation = () => database.Execute(session => 1);

            Assert.Throws<AccountCredentialStorageException>(operation);
        }

        [Test]
        public void Execute_ConnectionEntityFailure_PreservesOriginalCause()
        {
            var original = new EntityException();
            var database = new AccountCredentialDatabase(Substitute.For<ILoggerService>(), () => throw original);

            AccountCredentialStorageException failure = ExceptionCapture.Capture<AccountCredentialStorageException>(
                () => database.Execute(session => 1));

            Assert.That(failure?.InnerException, Is.SameAs(original));
        }

        [Test]
        public void Execute_ConfigurationFileMalformed_TranslatesStorageFailure()
        {
            var database = new AccountCredentialDatabase(Substitute.For<ILoggerService>(),
                () => throw new ConfigurationErrorsException());

            TestDelegate operation = () => database.Execute(session => 1);

            Assert.Throws<AccountCredentialStorageException>(operation);
        }

        [Test]
        public void ExecuteProviderOperation_ConnectionStateFails_PreservesCause()
        {
            var original = new InvalidOperationException();

            AccountCredentialStorageException failure = ExceptionCapture.Capture<AccountCredentialStorageException>(
                () => AccountCredentialSqlSession.ExecuteProviderOperation<int>(() => throw original));

            Assert.That(failure?.InnerException, Is.SameAs(original));
        }

        [Test]
        public void ExecuteCryptographicOperation_ProviderFails_PreservesCause()
        {
            var original = new CryptographicException();

            AccountCredentialCryptographyException failure =
                ExceptionCapture.Capture<AccountCredentialCryptographyException>(
                () => AccountCredentialCryptography.ExecuteCryptographicOperation<string>(() => throw original));

            Assert.That(failure?.InnerException, Is.SameAs(original));
        }

        [Test]
        public void ExecuteCryptographicOperation_PermissionsFail_TranslatesSecurityFailure()
        {
            TestDelegate operation = () => AccountCredentialCryptography.ExecuteCryptographicOperation<string>(
                () => throw new SecurityException());

            TestDelegate execute = operation;

            Assert.Throws<AccountCredentialCryptographyException>(execute);
        }

        [Test]
        public void IsAccountEmailPermanentlyBlocked_ConfigurationFails_TranslatesStorageFailure()
        {
            var repository = new BlockedAccountEmailRepository(Substitute.For<ILoggerService>(),
                () => throw new ConfigurationErrorsException());

            TestDelegate operation = () => repository.IsAccountEmailPermanentlyBlocked("pilot@example.com");

            Assert.Throws<UserAccountStorageException>(operation);
        }

        [Test]
        public void IsAccountEmailPermanentlyBlocked_ConnectionSettingMissing_TranslatesStorageFailure()
        {
            var repository = new BlockedAccountEmailRepository(Substitute.For<ILoggerService>(),
                () => throw new InvalidOperationException());

            TestDelegate operation = () => repository.IsAccountEmailPermanentlyBlocked("pilot@example.com");

            Assert.Throws<UserAccountStorageException>(operation);
        }
    }
}
