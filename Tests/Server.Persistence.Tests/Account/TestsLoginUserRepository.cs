using System;
using System.Configuration;
using System.Data.Entity;
using System.Data.Entity.Core;
using System.Data.Entity.Infrastructure;
using Application.Models;
using Application.Ports;
using NSubstitute;
using NUnit.Framework;
using Persistence.Entities;
using Persistence.Repository;
using TestSupport;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Server.Persistence.Tests.Account
{
    [TestFixture]
    public sealed class TestsLoginUserRepository
    {
        private const int UserId = 7;
        private const string Email = "pilot@example.com";

        [Test]
        public void UpdateLastLogin_SaveFails_PreservesDatabaseFailure()
        {
            var databaseFailure = new DbUpdateException("test storage failure");
            TrickTakingMissionsBDEntities context = CreateContext();
            context.SaveChanges().Returns(callInfo => throw databaseFailure);
            var repository = new UserRepository(Substitute.For<ILoggerService>(), () => context,
                Substitute.For<IDatabaseRecoveryMonitor>());

            UserAccountStorageException failure = ExceptionCapture.Capture<UserAccountStorageException>(
                () => repository.UpdateLastLogin(UserId));

            Assert.That(failure?.InnerException, Is.SameAs(databaseFailure));
        }

        [Test]
        public void UpdateLastLogin_DatabaseUnavailable_TranslatesStorageFailure()
        {
            TrickTakingMissionsBDEntities context = CreateContext();
            context.User.Find(UserId).Returns(callInfo => throw new EntityException());
            var repository = new UserRepository(Substitute.For<ILoggerService>(), () => context,
                Substitute.For<IDatabaseRecoveryMonitor>());

            TestDelegate operation = () => repository.UpdateLastLogin(UserId);

            Assert.Throws<UserAccountStorageException>(operation);
        }

        [Test]
        public void GetUserByEmail_DatabaseUnavailable_TranslatesStorageFailure()
        {
            TrickTakingMissionsBDEntities context = CreateContext();
            context.User.Returns(callInfo => throw new EntityException());
            var repository = new UserRepository(Substitute.For<ILoggerService>(), () => context,
                Substitute.For<IDatabaseRecoveryMonitor>());

            TestDelegate operation = () => repository.GetUserByEmail(Email);

            Assert.Throws<UserAccountStorageException>(operation);
        }

        [Test]
        public void GetUserById_DatabaseUnavailable_TranslatesStorageFailure()
        {
            TrickTakingMissionsBDEntities context = CreateContext();
            context.User.Find(UserId).Returns(callInfo => throw new EntityException());
            var repository = new UserRepository(Substitute.For<ILoggerService>(), () => context,
                Substitute.For<IDatabaseRecoveryMonitor>());

            TestDelegate operation = () => repository.GetUserById(UserId);

            Assert.Throws<UserAccountStorageException>(operation);
        }

        [Test]
        public void GetUserByEmail_ConnectionSettingMissing_TranslatesConfigurationFailure()
        {
            var repository = new UserRepository(Substitute.For<ILoggerService>(),
                () => throw new InvalidOperationException("missing connection setting"),
                Substitute.For<IDatabaseRecoveryMonitor>());

            TestDelegate operation = () => repository.GetUserByEmail(Email);

            Assert.Throws<UserAccountStorageException>(operation);
        }

        [Test]
        public void GetUserByEmail_ConfigurationMalformed_TranslatesConfigurationFailure()
        {
            var repository = new UserRepository(Substitute.For<ILoggerService>(),
                () => throw new ConfigurationErrorsException(), Substitute.For<IDatabaseRecoveryMonitor>());

            TestDelegate operation = () => repository.GetUserByEmail(Email);

            Assert.Throws<UserAccountStorageException>(operation);
        }

        [Test]
        public void GetUserByEmail_ProgrammingDefect_PropagatesDefect()
        {
            var repository = new UserRepository(Substitute.For<ILoggerService>(),
                () => throw new NullReferenceException(), Substitute.For<IDatabaseRecoveryMonitor>());

            TestDelegate operation = () => repository.GetUserByEmail(Email);

            Assert.Throws<NullReferenceException>(operation);
        }

        private static TrickTakingMissionsBDEntities CreateContext()
        {
            TrickTakingMissionsBDEntities context = Substitute.For<TrickTakingMissionsBDEntities>();
            DbSet<User> users = Substitute.For<DbSet<User>>();
            users.Find(UserId).Returns(new User
            {
                IdUser = UserId,
                Email = Email,
                Status = 1
            });
            context.User.Returns(users);
            return context;
        }
    }
}
