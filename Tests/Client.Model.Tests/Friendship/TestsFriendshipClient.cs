using System;
using System.Linq;
using System.ServiceModel;
using System.Threading.Tasks;
using Model.Services;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions.Ports;
using IFriendshipServiceCallback = Model.IFriendShipService.IFriendshipServiceCallback;

namespace Client.Model.Tests.Friendship
{
    [TestFixture]
    public sealed class TestsFriendshipClient
    {
        private const int UserId = 7;

        private IFriendshipServiceClientFactory _serviceClientFactory;
        private IFriendshipServiceClient _connection;
        private IFriendshipServiceClient _replacement;
        private FriendshipClient _client;

        [SetUp]
        public void SetUp()
        {
            _connection = Substitute.For<IFriendshipServiceClient>();
            _replacement = Substitute.For<IFriendshipServiceClient>();
            _serviceClientFactory = Substitute.For<IFriendshipServiceClientFactory>();
            _serviceClientFactory.CreateServiceClient(Arg.Any<IFriendshipServiceCallback>()).Returns(_connection);
            _client = new FriendshipClient(Substitute.For<ILoggerService>(), _serviceClientFactory);
        }

        [TearDown]
        public void TearDown()
        {
            _client.Dispose();
        }

        [TestCase(CommunicationState.Faulted)]
        [TestCase(CommunicationState.Closed)]
        public async Task SubscribeSocialEventsAsync_ChannelIsUnusable_SendsRequestOnReplacementAsync(
            CommunicationState replacedState)
        {
            ConfigureChannelReplacement(replacedState);

            await _client.SubscribeSocialEventsAsync(UserId);

            Assert.That(CountCalls(_replacement, nameof(IFriendshipServiceClient.SubscribeSocialEventsAsync)),
                Is.EqualTo(1));
        }

        [Test]
        public async Task ConnectionErrorOccurred_ReplacementFaults_ReportsCommunicationErrorAsync()
        {
            AuthenticationErrorType? reportedError = null;
            ConfigureChannelReplacement(CommunicationState.Faulted);
            await _client.SubscribeSocialEventsAsync(UserId);
            _client.ConnectionErrorOccurred += (_, e) => reportedError = e.ErrorType;

            _replacement.Faulted += Raise.Event<EventHandler>(_replacement, EventArgs.Empty);

            Assert.That(reportedError, Is.EqualTo(AuthenticationErrorType.CommunicationError));
        }

        [Test]
        public async Task SubscribeSocialEventsAsync_ChannelIsFaulted_AbortsReplacedChannelAsync()
        {
            ConfigureChannelReplacement(CommunicationState.Faulted);

            await _client.SubscribeSocialEventsAsync(UserId);

            Assert.That(CountCalls(_connection, nameof(IFriendshipServiceClient.Abort)), Is.EqualTo(1));
        }

        [Test]
        public async Task SubscribeSocialEventsAsync_AbortedChannelCloses_DoesNotReportConnectionErrorAsync()
        {
            int reportedErrors = 0;
            ConfigureChannelReplacement(CommunicationState.Faulted);
            _connection.When(connection => connection.Abort())
                .Do(_ => _connection.Closed += Raise.Event<EventHandler>(_connection, EventArgs.Empty));
            _client.ConnectionErrorOccurred += (_, _) => reportedErrors++;

            await _client.SubscribeSocialEventsAsync(UserId);

            Assert.That(reportedErrors, Is.Zero);
        }

        [Test]
        public async Task ConnectionErrorOccurred_ReplacedChannelFaults_DoesNotReportErrorAsync()
        {
            int reportedErrors = 0;
            ConfigureChannelReplacement(CommunicationState.Faulted);
            await _client.SubscribeSocialEventsAsync(UserId);
            _client.ConnectionErrorOccurred += (_, _) => reportedErrors++;

            _connection.Faulted += Raise.Event<EventHandler>(_connection, EventArgs.Empty);

            Assert.That(reportedErrors, Is.Zero);
        }

        [Test]
        public void ConnectionErrorOccurred_ChannelFaults_ReportsCommunicationError()
        {
            AuthenticationErrorType? reportedError = null;
            _client.ConnectionErrorOccurred += (_, e) => reportedError = e.ErrorType;

            _connection.Faulted += Raise.Event<EventHandler>(_connection, EventArgs.Empty);

            Assert.That(reportedError, Is.EqualTo(AuthenticationErrorType.CommunicationError));
        }

        [Test]
        public void ConnectionErrorOccurred_ChannelCloses_ReportsCommunicationError()
        {
            AuthenticationErrorType? reportedError = null;
            _client.ConnectionErrorOccurred += (_, e) => reportedError = e.ErrorType;

            _connection.Closed += Raise.Event<EventHandler>(_connection, EventArgs.Empty);

            Assert.That(reportedError, Is.EqualTo(AuthenticationErrorType.CommunicationError));
        }

        private void ConfigureChannelReplacement(CommunicationState replacedState)
        {
            _connection.State.Returns(replacedState);
            _serviceClientFactory.CreateServiceClient(Arg.Any<IFriendshipServiceCallback>()).Returns(_replacement);
        }

        private static int CountCalls(IFriendshipServiceClient connection, string methodName)
        {
            return connection.ReceivedCalls().Count(call => call.GetMethodInfo().Name == methodName);
        }
    }
}
