using System;
using System.Data.SqlClient;
using Application.Ports;
using NSubstitute;
using NUnit.Framework;
using Persistence.Repository;
using TestSupport;

namespace Server.Persistence.Tests.Connection
{
    [TestFixture]
    public sealed class TestsPersistenceSqlConnection
    {
        [Test]
        public void Open_DatabaseUnavailable_ReportsSameFailure()
        {
            Exception reportedFailure = null;
            IDatabaseRecoveryMonitor recoveryMonitor = Substitute.For<IDatabaseRecoveryMonitor>();
            recoveryMonitor.ReportFailure(Arg.Do<Exception>(failure => reportedFailure = failure));

            SqlException thrownFailure = ExceptionCapture.Capture<SqlException>(
                () => PersistenceSqlConnection.Open(UnavailableDatabase.ConnectionString, recoveryMonitor));

            Assert.That(reportedFailure, Is.Not.Null.And.SameAs(thrownFailure));
        }
    }
}
