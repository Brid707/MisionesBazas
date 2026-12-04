using System;
using System.Linq;
using System.ServiceModel;
using Model.Services;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Client.Model.Tests
{
    [TestFixture]
    public sealed class TestsGameChannelCloser
    {
        [TestCase(true)]
        [TestCase(false)]
        public void CloseChannel_CloseFailure_AbortsChannel(bool hasTimedOut)
        {
            ICommunicationObject channel = Substitute.For<ICommunicationObject>();
            channel.State.Returns(CommunicationState.Opened);
            channel.When(connection => connection.Close()).Do(_ => ThrowCloseFailure(hasTimedOut));

            GameChannelCloser.CloseChannel(channel, Substitute.For<ILoggerService>());

            Assert.That(channel.ReceivedCalls().Count(call => call.GetMethodInfo().Name == "Abort"), Is.EqualTo(1));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void CloseChannel_CloseFailure_DoesNotPropagateFailure(bool hasTimedOut)
        {
            ICommunicationObject channel = Substitute.For<ICommunicationObject>();
            channel.State.Returns(CommunicationState.Opened);
            channel.When(connection => connection.Close()).Do(_ => ThrowCloseFailure(hasTimedOut));

            TestDelegate closeChannel = () => GameChannelCloser.CloseChannel(channel, Substitute.For<ILoggerService>());

            Assert.That(closeChannel, Throws.Nothing);
        }

        private static void ThrowCloseFailure(bool hasTimedOut)
        {
            if (hasTimedOut)
            {
                throw new TimeoutException();
            }

            throw new CommunicationException();
        }
    }
}
