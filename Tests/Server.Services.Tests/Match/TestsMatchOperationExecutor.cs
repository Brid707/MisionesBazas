using System;
using System.Security.Cryptography;
using System.ServiceModel;
using NSubstitute;
using NUnit.Framework;
using Services.DataContracts;
using Services.Services;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Server.Services.Tests.Match
{
    [TestFixture]
    public sealed class TestsMatchOperationExecutor
    {
        private const string FailureCode = "OperationUnavailable";
        private const string InternalDetail = "internal storage detail";
        private const int ExpectedResult = 7;

        private ILoggerService _logger;
        private MatchOperationExecutor _executor;

        [SetUp]
        public void SetUp()
        {
            _logger = Substitute.For<ILoggerService>();
            _executor = new MatchOperationExecutor(_logger);
        }

        [Test]
        public void Execute_SuccessfulOperation_ReturnsItsResult()
        {
            Assert.That(_executor.Execute(() => ExpectedResult, FailureCode), Is.EqualTo(ExpectedResult));
        }

        [TestCase(typeof(ArgumentException))]
        [TestCase(typeof(InvalidOperationException))]
        [TestCase(typeof(CryptographicException))]
        public void Execute_InternalFailure_HidesExceptionMessage(Type failureType)
        {
            FaultException<MatchAccessFault> fault = CaptureFault(CreateFailure(failureType));

            Assert.That(fault.Reason.ToString(), Does.Not.Contain(InternalDetail));
        }

        [Test]
        public void Execute_InternalFailure_ReportsFailureCode()
        {
            FaultException<MatchAccessFault> fault = CaptureFault(new InvalidOperationException(InternalDetail));

            Assert.That(fault.Detail.FailureCode, Is.EqualTo(FailureCode));
        }

        [Test]
        public void Execute_InternalFailure_LogsOriginalException()
        {
            var failure = new InvalidOperationException(InternalDetail);

            CaptureFault(failure);

            _logger.Received(1).Error(failure, Arg.Any<string>(), Arg.Any<object[]>());
        }

        private FaultException<MatchAccessFault> CaptureFault(Exception failure)
        {
            return Assert.Throws<FaultException<MatchAccessFault>>(
                () => _executor.Execute<int>(() => throw failure, FailureCode));
        }

        private static Exception CreateFailure(Type failureType)
        {
            return (Exception)Activator.CreateInstance(failureType, InternalDetail);
        }
    }
}
