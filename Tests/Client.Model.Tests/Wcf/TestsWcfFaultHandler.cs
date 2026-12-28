using System;
using System.Collections.Generic;
using System.Linq;
using System.ServiceModel;
using System.Threading.Tasks;
using Model.Services;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Client.Model.Tests.Wcf
{
    [TestFixture]
    public sealed class TestsWcfFaultHandler
    {
        private const string OperationName = "SampleOperation";
        private const string Response = "response";
        private ICommunicationObject _channel;
        private ILoggerService _logger;
        private List<AuthenticationErrorType> _reportedErrors;
        private WcfFaultHandler _handler;

        [SetUp]
        public void SetUp()
        {
            _channel = Substitute.For<ICommunicationObject>();
            _channel.State.Returns(CommunicationState.Faulted);
            _logger = Substitute.For<ILoggerService>();
            _reportedErrors = new List<AuthenticationErrorType>();
            _handler = new WcfFaultHandler(_logger, _reportedErrors.Add);
        }

        [Test]
        public async Task ExecuteAsync_RequestSucceeds_ReturnsResponseAsync()
        {
            string result = await _handler.ExecuteAsync(() => Task.FromResult(Response), OperationName);

            Assert.That(result, Is.EqualTo(Response));
        }

        [TestCaseSource(nameof(CreateFaultCases))]
        public async Task ExecuteAsync_TransportFails_ReportsMatchingErrorAsync(Exception fault,
            AuthenticationErrorType expectedError)
        {
            await _handler.ExecuteAsync(() => Task.FromException<string>(fault), OperationName);

            Assert.That(_reportedErrors, Is.EqualTo(new[] { expectedError }));
        }

        [Test]
        public async Task ExecuteAsync_TransportFails_ReturnsDefaultAsync()
        {
            string result = await _handler.ExecuteAsync(() => Task.FromException<string>(new TimeoutException()),
                OperationName);

            Assert.That(result, Is.Null);
        }

        [Test]
        public void ExecuteAsync_ProgrammingDefect_PropagatesDefect()
        {
            AsyncTestDelegate operation = () => _handler.ExecuteAsync<string>(
                () => throw new NullReferenceException(), OperationName);

            Assert.That(operation, Throws.TypeOf<NullReferenceException>());
        }

        [TestCaseSource(nameof(CreateFaultCases))]
        public async Task ExecuteAndCloseOnFaultAsync_TransportFails_ReleasesChannelAsync(Exception fault,
            AuthenticationErrorType expectedError)
        {
            await _handler.ExecuteAndCloseOnFaultAsync(() => Task.FromException<string>(fault), OperationName,
                () => _channel);

            Assert.That(CountAborts(), Is.EqualTo(1), expectedError.ToString());
        }

        [Test]
        public async Task ExecuteAndCloseOnFaultAsync_RequestSucceeds_KeepsChannelAsync()
        {
            await _handler.ExecuteAndCloseOnFaultAsync(() => Task.FromResult(Response), OperationName,
                () => _channel);

            Assert.That(CountAborts(), Is.Zero);
        }

        private static IEnumerable<TestCaseData> CreateFaultCases()
        {
            yield return new TestCaseData(new EndpointNotFoundException(), AuthenticationErrorType.ConnectionFailed);
            yield return new TestCaseData(new TimeoutException(), AuthenticationErrorType.Timeout);
            yield return new TestCaseData(new CommunicationException(), AuthenticationErrorType.CommunicationError);
        }

        private int CountAborts()
        {
            return _channel.ReceivedCalls().Count(call =>
                call.GetMethodInfo().Name == nameof(ICommunicationObject.Abort));
        }
    }
}
