using System;
using System.Data.Entity.Core;
using System.Data.SqlClient;
using System.Linq;
using System.Threading;
using NSubstitute;
using NUnit.Framework;
using Persistence.Repository;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Server.Persistence.Tests.Connection
{
    [TestFixture]
    public sealed class TestsDatabaseRecoveryMonitor
    {
        private const int ProbeIntervalMilliseconds = 10;
        private const int QuietPeriodMilliseconds = 150;
        private const int RecoveryTimeoutMilliseconds = 5000;
        private const int SingleOccurrence = 1;
        private const int OutageCount = 2;
        private const int ThirdProbeNumber = 3;
        private const int ConnectionSeverity = 20;
        private const int QuerySeverity = 14;
        private const int ApplicationSeverity = 16;
        private const int DatabaseUnavailableSeverity = 11;
        private const int DuplicateKeyErrorNumber = 2627;
        private const int MissingExperienceErrorNumber = 51114;
        private const int DatabaseUnavailableErrorNumber = 4060;

        private SqlException _connectionFailure;
        private ILoggerService _logger;
        private DatabaseRecoveryMonitor _monitor;
        private ManualResetEventSlim _probeGate;
        private ManualResetEventSlim _recovered;
        private int _successfulProbeNumber;
        private int _probeCount;
        private int _clearCount;
        private int _recoveryCount;

        [OneTimeSetUp]
        public void CaptureConnectionFailure()
        {
            _connectionFailure = UnavailableDatabase.CaptureFailure();
        }

        [SetUp]
        public void CreateMonitor()
        {
            _successfulProbeNumber = SingleOccurrence;
            _probeCount = 0;
            _clearCount = 0;
            _recoveryCount = 0;
            _probeGate = new ManualResetEventSlim(true);
            _recovered = new ManualResetEventSlim();
            _logger = Substitute.For<ILoggerService>();
            _monitor = new DatabaseRecoveryMonitor(new DatabaseRecoveryDependencyContext
            {
                ProbeConnection = Probe,
                ClearConnectionPools = () => Interlocked.Increment(ref _clearCount),
                ProbeInterval = TimeSpan.FromMilliseconds(ProbeIntervalMilliseconds)
            }, _logger);
            _monitor.DatabaseRecovered += OnDatabaseRecovered;
        }

        [TearDown]
        public void DisposeMonitor()
        {
            _monitor.Dispose();
            _probeGate.Dispose();
            _recovered.Dispose();
        }

        [Test]
        public void ReportFailure_NoConnectionFailure_DoesNotProbe()
        {
            var queryFailure = new InvalidOperationException();

            _monitor.ReportFailure(queryFailure);
            Thread.Sleep(QuietPeriodMilliseconds);

            Assert.That(_probeCount, Is.Zero);
        }

        [Test]
        public void ReportFailure_RepeatedDuringOutage_KeepsSingleProbe()
        {
            _probeGate.Reset();
            _monitor.ReportFailure(_connectionFailure);

            _monitor.ReportFailure(_connectionFailure);
            _probeGate.Set();
            _recovered.Wait(RecoveryTimeoutMilliseconds);
            Thread.Sleep(QuietPeriodMilliseconds);

            Assert.That(_probeCount, Is.EqualTo(SingleOccurrence));
        }

        [Test]
        public void ReportFailure_DatabaseStillDown_KeepsPools()
        {
            _successfulProbeNumber = int.MaxValue;

            _monitor.ReportFailure(_connectionFailure);
            Thread.Sleep(QuietPeriodMilliseconds);

            Assert.That(_clearCount, Is.Zero);
        }

        [Test]
        public void ReportFailure_FirstProbesFail_RetriesUntilReachable()
        {
            _successfulProbeNumber = ThirdProbeNumber;

            _monitor.ReportFailure(_connectionFailure);
            _recovered.Wait(RecoveryTimeoutMilliseconds);

            Assert.That(_probeCount, Is.EqualTo(ThirdProbeNumber));
        }

        [Test]
        public void ReportFailure_ProbesRepeatSameError_LogsErrorOnce()
        {
            _successfulProbeNumber = ThirdProbeNumber;

            _monitor.ReportFailure(_connectionFailure);
            _recovered.Wait(RecoveryTimeoutMilliseconds);

            Assert.That(CountLoggedProbeErrors(), Is.EqualTo(SingleOccurrence));
        }

        [Test]
        public void ReportFailure_DatabaseReachable_ClearsPoolsOnce()
        {
            _successfulProbeNumber = SingleOccurrence;

            _monitor.ReportFailure(_connectionFailure);
            _recovered.Wait(RecoveryTimeoutMilliseconds);
            Thread.Sleep(QuietPeriodMilliseconds);

            Assert.That(_clearCount, Is.EqualTo(SingleOccurrence));
        }

        [Test]
        public void ReportFailure_DatabaseReachable_AnnouncesRecoveryOnce()
        {
            _successfulProbeNumber = SingleOccurrence;

            _monitor.ReportFailure(_connectionFailure);
            _recovered.Wait(RecoveryTimeoutMilliseconds);
            Thread.Sleep(QuietPeriodMilliseconds);

            Assert.That(_recoveryCount, Is.EqualTo(SingleOccurrence));
        }

        [Test]
        public void ReportFailure_SecondOutage_AnnouncesRecoveryAgain()
        {
            _monitor.ReportFailure(_connectionFailure);
            _recovered.Wait(RecoveryTimeoutMilliseconds);
            _recovered.Reset();

            _monitor.ReportFailure(_connectionFailure);
            _recovered.Wait(RecoveryTimeoutMilliseconds);

            Assert.That(_recoveryCount, Is.EqualTo(OutageCount));
        }

        [Test]
        public void ReportFailure_WrappedConnectionFailure_AnnouncesRecovery()
        {
            var wrappedFailure = new EntityException(string.Empty, _connectionFailure);

            _monitor.ReportFailure(wrappedFailure);
            bool hasRecovered = _recovered.Wait(RecoveryTimeoutMilliseconds);

            Assert.That(hasRecovered, Is.True);
        }

        [Test]
        public void ReportFailure_AfterDispose_DoesNotProbe()
        {
            _monitor.Dispose();

            _monitor.ReportFailure(_connectionFailure);
            Thread.Sleep(QuietPeriodMilliseconds);

            Assert.That(_probeCount, Is.Zero);
        }

        [Test]
        public void Dispose_DuringOutage_PreventsRecovery()
        {
            _probeGate.Reset();
            _monitor.ReportFailure(_connectionFailure);

            _monitor.Dispose();
            _probeGate.Set();
            Thread.Sleep(QuietPeriodMilliseconds);

            Assert.That(_recoveryCount, Is.Zero);
        }

        [TestCase(UnavailableDatabase.ErrorNumber, ConnectionSeverity, true)]
        [TestCase(DatabaseUnavailableErrorNumber, DatabaseUnavailableSeverity, true)]
        [TestCase(DuplicateKeyErrorNumber, QuerySeverity, false)]
        [TestCase(MissingExperienceErrorNumber, ApplicationSeverity, false)]
        public void IsConnectionError_SqlError_DistinguishesOutage(int errorNumber, int severity, bool isOutage)
        {
            bool isConnectionError = DatabaseRecoveryMonitor.IsConnectionError(errorNumber, severity);

            Assert.That(isConnectionError, Is.EqualTo(isOutage));
        }

        private void Probe()
        {
            _probeGate.Wait(RecoveryTimeoutMilliseconds);
            if (Interlocked.Increment(ref _probeCount) < _successfulProbeNumber)
            {
                throw _connectionFailure;
            }
        }

        private int CountLoggedProbeErrors()
        {
            return _logger.ReceivedCalls().Count(call => call.GetArguments().OfType<object[]>()
                .Any(messageArguments => messageArguments.Contains(_connectionFailure.Number)));
        }

        private void OnDatabaseRecovered(object sender, EventArgs e)
        {
            Interlocked.Increment(ref _recoveryCount);
            _recovered.Set();
        }
    }
}
