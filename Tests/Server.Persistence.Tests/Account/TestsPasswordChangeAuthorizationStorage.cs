using System;
using System.Configuration;
using System.Data.Entity.Core;
using System.Data.SqlClient;

using Application.Models;
using NSubstitute;
using NUnit.Framework;
using Persistence.Repository;
using TestSupport;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Server.Persistence.Tests.Account
{
    [TestFixture]
    public sealed class TestsPasswordChangeAuthorizationStorage
    {
        private const int AccountUserId = 101;

        [TestCase("Configuration")]
        [TestCase("Entity")]
        [TestCase("ConnectionState")]
        [TestCase("ConnectionArgument")]
        public void GetAccountInfractionState_ConnectionFails_TranslatesStorageFailure(string failureName)
        {
            var repository = new ChatInfractionRepository(Substitute.For<ILoggerService>(),
                () => FailConnection(failureName));

            TestDelegate operation = () => repository.GetAccountInfractionState(AccountUserId);

            Assert.That(operation, Throws.TypeOf<ChatModerationPersistenceException>());
        }

        [Test]
        public void GetAccountInfractionState_ConfigurationFails_PreservesCause()
        {
            var original = new ConfigurationErrorsException();
            var repository = new ChatInfractionRepository(Substitute.For<ILoggerService>(), () => throw original);

            ChatModerationPersistenceException failure = ExceptionCapture.Capture<ChatModerationPersistenceException>(
                () => repository.GetAccountInfractionState(AccountUserId));

            Assert.That(failure?.InnerException, Is.SameAs(original));
        }

        [Test]
        public void GetAccountInfractionState_ProgrammingDefect_IsNotReportedAsStorageFailure()
        {
            var repository = new ChatInfractionRepository(Substitute.For<ILoggerService>(),
                () => throw new NullReferenceException());

            TestDelegate operation = () => repository.GetAccountInfractionState(AccountUserId);

            Assert.That(operation, Throws.TypeOf<NullReferenceException>());
        }

        private static SqlConnection FailConnection(string failureName)
        {
            switch (failureName)
            {
                case "Configuration":
                    throw new ConfigurationErrorsException();
                case "Entity":
                    throw new EntityException();
                case "ConnectionState":
                    throw new InvalidOperationException();
                default:
                    throw new ArgumentException();
            }
        }
    }
}
