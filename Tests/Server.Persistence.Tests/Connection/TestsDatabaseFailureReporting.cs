using System;
using System.Data.Entity.Core;
using Application.Models;
using Application.Ports;
using Domain;
using NSubstitute;
using NUnit.Framework;
using Persistence.Repository;
using TestSupport;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Server.Persistence.Tests.Connection
{
    [TestFixture]
    public sealed class TestsDatabaseFailureReporting
    {
        private const int UserId = 7;
        private const int OtherUserId = 8;

        private EntityException _connectionFailure;
        private Exception _reportedFailure;
        private ILoggerService _logger;
        private IDatabaseRecoveryMonitor _recoveryMonitor;

        [SetUp]
        public void CreateRecoveryMonitor()
        {
            _connectionFailure = new EntityException();
            _reportedFailure = null;
            _logger = Substitute.For<ILoggerService>();
            _recoveryMonitor = Substitute.For<IDatabaseRecoveryMonitor>();
            _recoveryMonitor.ReportFailure(Arg.Do<Exception>(failure => _reportedFailure = failure));
        }

        [Test]
        public void GetOwnProfile_DatabaseUnavailable_ReportsFailure()
        {
            var repository = new PlayerProfileRepository(_logger, _recoveryMonitor, () => throw _connectionFailure);

            ExceptionCapture.Capture<PlayerProfileUnavailableException>(() => repository.GetOwnProfile(UserId));

            Assert.That(_reportedFailure, Is.SameAs(_connectionFailure));
        }

        [Test]
        public void UpdateEquippedCardSkin_DatabaseUnavailable_ReportsFailure()
        {
            var repository = new PlayerProfileRepository(_logger, _recoveryMonitor, () => throw _connectionFailure);

            ExceptionCapture.Capture<PlayerProfileUnavailableException>(
                () => repository.UpdateEquippedCardSkin(UserId, CardSkin.Silver));

            Assert.That(_reportedFailure, Is.SameAs(_connectionFailure));
        }

        [Test]
        public void BlockPlayer_DatabaseUnavailable_ReportsFailure()
        {
            var repository = new FriendshipRepository(_logger, _recoveryMonitor, () => throw _connectionFailure);

            ExceptionCapture.Capture<InvalidOperationException>(() => repository.BlockPlayer(UserId, OtherUserId));

            Assert.That(_reportedFailure, Is.SameAs(_connectionFailure));
        }

        [Test]
        public void GetUserById_DatabaseUnavailable_ReportsFailure()
        {
            var repository = new UserRepository(_logger, () => throw _connectionFailure, _recoveryMonitor);

            ExceptionCapture.Capture<UserAccountStorageException>(() => repository.GetUserById(UserId));

            Assert.That(_reportedFailure, Is.SameAs(_connectionFailure));
        }
    }
}
