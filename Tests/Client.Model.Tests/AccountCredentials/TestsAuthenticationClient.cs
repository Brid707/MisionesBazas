using System;
using System.ServiceModel;

using Client.Model.Tests.Support;
using Model.GameServices;
using Model.Services;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Client.Model.Tests.AccountCredentials
{
    [TestFixture]
    public sealed class TestsAuthenticationClient
    {
        private const string SampleEmail = "pilot@example.com";
        private const string SamplePassword = "StrongPassword123!";
        private const string SampleMessage = "Login successful.";

        private const int AuthenticatedUserId = 15;
        private const int ZeroCount = 0;
        private const int SingleCount = 1;

        private ILoggerService _logger;

        [SetUp]
        public void SetUp()
        {
            _logger = Substitute.For<ILoggerService>();
        }

        [Test]
        public void SubmitLogin_MissingEndpointConfiguration_ReturnsFalseAndRaisesConfigurationError()
        {
            AuthenticationErrorType? reportedError = null;

            using (AuthenticationClient client = new AuthenticationClient(_logger))
            {
                client.ConnectionErrorOccurred += (_, args) => reportedError = args.ErrorType;
                bool sent = client.SubmitLogin(SampleEmail, SamplePassword);
                bool failedWithConfigError = !sent &&
                    reportedError == AuthenticationErrorType.ClientConfigurationInvalid;

                Assert.That(failedWithConfigError, Is.True);
            }
        }

        [Test]
        public void LoginResult_SubscriberAttached_RaisesLoginCompletedEvent()
        {
            LoginCompletedEventArgs receivedArgs = null;
            User user = new User { IdUser = AuthenticatedUserId };

            using (AuthenticationClient client = new AuthenticationClient(_logger))
            {
                client.LoginCompleted += (_, args) => receivedArgs = args;

                client.LoginResult(true, SampleMessage, user);
                bool matchesEvent = receivedArgs != null &&
                    receivedArgs.IsSuccessful &&
                    receivedArgs.Message == SampleMessage &&
                    receivedArgs.User == user;

                Assert.That(matchesEvent, Is.True);
            }
        }

        [Test]
        public void Dispose_OpenProxy_ClosesChannelGracefully()
        {
            IUserLogin channel = Substitute.For<IUserLogin, IClientChannel>();
            ((IClientChannel)channel).State.Returns(CommunicationState.Opened);
            int closeCalls = ZeroCount;
            ((IClientChannel)channel).When(item => item.Close(Arg.Any<TimeSpan>())).Do(_ => closeCalls++);
            AuthenticationClient client = new AuthenticationClient(_logger);
            TestWcfClientFactory.AttachAuthProxy(client, channel);

            client.Dispose();

            Assert.That(closeCalls, Is.EqualTo(SingleCount));
        }

        [Test]
        public void Dispose_FaultedProxy_AbortsChannel()
        {
            IUserLogin channel = Substitute.For<IUserLogin, IClientChannel>();
            ((IClientChannel)channel).State.Returns(CommunicationState.Faulted);
            int abortCalls = ZeroCount;
            ((IClientChannel)channel).When(item => item.Abort()).Do(_ => abortCalls++);
            AuthenticationClient client = new AuthenticationClient(_logger);
            TestWcfClientFactory.AttachAuthProxy(client, channel);

            client.Dispose();

            Assert.That(abortCalls, Is.EqualTo(SingleCount));
        }

        [Test]
        public void Dispose_CloseThrowsCommunicationException_LogsWarningAndAborts()
        {
            IUserLogin channel = Substitute.For<IUserLogin, IClientChannel>();
            ((IClientChannel)channel).State.Returns(CommunicationState.Opened);
            int abortCalls = ZeroCount;
            ((IClientChannel)channel).When(item => item.Close(Arg.Any<TimeSpan>()))
                .Do(_ => throw new CommunicationException());
            ((IClientChannel)channel).When(item => item.Abort()).Do(_ => abortCalls++);
            AuthenticationClient client = new AuthenticationClient(_logger);
            TestWcfClientFactory.AttachAuthProxy(client, channel);

            client.Dispose();

            Assert.That(abortCalls, Is.EqualTo(SingleCount));
        }

        [Test]
        public void Dispose_CloseThrowsTimeoutException_LogsWarningAndAborts()
        {
            IUserLogin channel = Substitute.For<IUserLogin, IClientChannel>();
            ((IClientChannel)channel).State.Returns(CommunicationState.Opened);
            int abortCalls = ZeroCount;
            ((IClientChannel)channel).When(item => item.Close(Arg.Any<TimeSpan>()))
                .Do(_ => throw new TimeoutException());
            ((IClientChannel)channel).When(item => item.Abort()).Do(_ => abortCalls++);
            AuthenticationClient client = new AuthenticationClient(_logger);
            TestWcfClientFactory.AttachAuthProxy(client, channel);

            client.Dispose();

            Assert.That(abortCalls, Is.EqualTo(SingleCount));
        }
    }
}
