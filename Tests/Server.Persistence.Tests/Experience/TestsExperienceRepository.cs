using System;
using System.Data.SqlClient;
using Application.Models;
using Application.Ports;
using NSubstitute;
using NUnit.Framework;
using Persistence.Repository;
using Server.Persistence.Tests.Connection;
using TestSupport;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Server.Persistence.Tests.Experience
{
    [TestFixture]
    public sealed class TestsExperienceRepository
    {
        private const int UserId = 7;
        private const int MissionNumber = 1;
        private const int MissionXp = 100;
        private const int LeaderboardSize = 20;
        private const int FirstRejectionErrorNumber = 51110;
        private const int MissingExperienceErrorNumber = 51114;
        private const int LastRejectionErrorNumber = 51115;
        private const int TimeoutErrorNumber = -2;
        private const int DeadlockErrorNumber = 1205;
        private const int MissingProcedureErrorNumber = 2812;
        private const int DatabaseUnavailableErrorNumber = 4060;

        private SqlException _connectionFailure;
        private Exception _reportedFailure;
        private ExperienceRepository _repository;

        [OneTimeSetUp]
        public void CaptureConnectionFailure()
        {
            _connectionFailure = UnavailableDatabase.CaptureFailure();
        }

        [SetUp]
        public void CreateRepository()
        {
            _reportedFailure = null;
            IDatabaseRecoveryMonitor recoveryMonitor = Substitute.For<IDatabaseRecoveryMonitor>();
            recoveryMonitor.ReportFailure(Arg.Do<Exception>(failure => _reportedFailure = failure));
            _repository = new ExperienceRepository(Substitute.For<ILoggerService>(), recoveryMonitor,
                () => throw _connectionFailure);
        }

        [Test]
        public void GrantMissionExperience_DatabaseUnavailable_ReportsFailure()
        {
            ExceptionCapture.Capture<InvalidOperationException>(
                () => _repository.GrantMissionExperience(CreateGrant()));

            Assert.That(_reportedFailure, Is.SameAs(_connectionFailure));
        }

        [Test]
        public void GrantMissionExperience_DatabaseUnavailable_ThrowsTemporaryFailure()
        {
            TestDelegate grantExperience = () => _repository.GrantMissionExperience(CreateGrant());

            Assert.That(grantExperience, Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public void GetPlayerLeaderboard_DatabaseUnavailable_ReportsFailure()
        {
            ExceptionCapture.Capture<InvalidOperationException>(
                () => _repository.GetPlayerLeaderboard(LeaderboardSize));

            Assert.That(_reportedFailure, Is.SameAs(_connectionFailure));
        }

        [TestCase(FirstRejectionErrorNumber, true)]
        [TestCase(MissingExperienceErrorNumber, true)]
        [TestCase(LastRejectionErrorNumber, true)]
        [TestCase(FirstRejectionErrorNumber - 1, false)]
        [TestCase(LastRejectionErrorNumber + 1, false)]
        [TestCase(TimeoutErrorNumber, false)]
        [TestCase(DeadlockErrorNumber, false)]
        [TestCase(MissingProcedureErrorNumber, false)]
        [TestCase(DatabaseUnavailableErrorNumber, false)]
        public void IsGrantRejection_SqlError_RecognizesPermanentFailures(int errorNumber, bool isRejection)
        {
            bool isGrantRejection = ExperienceRepository.IsGrantRejection(errorNumber);

            Assert.That(isGrantRejection, Is.EqualTo(isRejection));
        }

        private static MissionExperienceGrantRequest CreateGrant()
        {
            return new MissionExperienceGrantRequest
            {
                MatchId = Guid.NewGuid(),
                MissionNumber = MissionNumber,
                XpPerPlayer = MissionXp,
                EligibleUserIds = new[] { UserId }
            };
        }
    }
}
