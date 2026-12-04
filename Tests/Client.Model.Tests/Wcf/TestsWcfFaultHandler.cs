using System;
using System.Reflection;
using System.ServiceModel;

using Model.Services;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Client.Model.Tests.Wcf
{
    [TestFixture]
    public sealed class TestsWcfFaultHandler
    {
        private const string ModelAssemblyName = "Model";
        private const string WcfFaultHandlerTypeName = "Model.Services.WcfFaultHandler";
        private const string ReportFaultMethodName = "ReportFault";
        private const string ReportFaultAndCloseMethodName = "ReportFaultAndClose";
        private const string SampleOperationName = "AuthenticateUser";
        private const string FaultMessage = "Simulated WCF failure";

        [Test]
        public void ReportFault_EndpointNotFoundException_NotifiesConnectionFailedAndLogsError()
        {
            ILoggerService logger = Substitute.For<ILoggerService>();
            bool hasLoggedError = false;
            logger.When(log => log.Error(Arg.Any<Exception>(), Arg.Any<string>(), Arg.Any<object[]>()))
                .Do(_ => hasLoggedError = true);
            AuthenticationErrorType? notifiedError = null;
            object handler = CreateFaultHandler(logger, error => notifiedError = error);
            EndpointNotFoundException exception = new EndpointNotFoundException(FaultMessage);

            InvokeMethod(handler, ReportFaultMethodName, new[] { typeof(CommunicationException), typeof(string) },
                new object[] { exception, SampleOperationName });

            Assert.That(notifiedError == AuthenticationErrorType.ConnectionFailed && hasLoggedError, Is.True);
        }

        [Test]
        public void ReportFault_CommunicationException_NotifiesCommunicationErrorAndLogsError()
        {
            ILoggerService logger = Substitute.For<ILoggerService>();
            bool hasLoggedError = false;
            logger.When(log => log.Error(Arg.Any<Exception>(), Arg.Any<string>(), Arg.Any<object[]>()))
                .Do(_ => hasLoggedError = true);
            AuthenticationErrorType? notifiedError = null;
            object handler = CreateFaultHandler(logger, error => notifiedError = error);
            CommunicationException exception = new CommunicationException(FaultMessage);

            InvokeMethod(handler, ReportFaultMethodName, new[] { typeof(CommunicationException), typeof(string) },
                new object[] { exception, SampleOperationName });

            Assert.That(notifiedError == AuthenticationErrorType.CommunicationError && hasLoggedError, Is.True);
        }

        [Test]
        public void ReportFault_TimeoutException_NotifiesTimeoutAndLogsError()
        {
            ILoggerService logger = Substitute.For<ILoggerService>();
            bool hasLoggedError = false;
            logger.When(log => log.Error(Arg.Any<Exception>(), Arg.Any<string>(), Arg.Any<object[]>()))
                .Do(_ => hasLoggedError = true);
            AuthenticationErrorType? notifiedError = null;
            object handler = CreateFaultHandler(logger, error => notifiedError = error);
            TimeoutException exception = new TimeoutException(FaultMessage);

            InvokeMethod(handler, ReportFaultMethodName, new[] { typeof(TimeoutException), typeof(string) },
                new object[] { exception, SampleOperationName });

            Assert.That(notifiedError == AuthenticationErrorType.Timeout && hasLoggedError, Is.True);
        }

        [Test]
        public void ReportFaultAndClose_EndpointNotFoundWithOpenedChannel_ClosesChannelAndNotifiesConnectionFailed()
        {
            ICommunicationObject channel = Substitute.For<ICommunicationObject>();
            channel.State.Returns(CommunicationState.Opened);
            bool hasClosed = false;
            channel.When(target => target.Close()).Do(_ => hasClosed = true);
            AuthenticationErrorType? notifiedError = null;
            object handler = CreateFaultHandler(Substitute.For<ILoggerService>(), error => notifiedError = error);

            InvokeMethod(handler, ReportFaultAndCloseMethodName,
                new[] { typeof(CommunicationException), typeof(string), typeof(ICommunicationObject) },
                new object[] { new EndpointNotFoundException(FaultMessage), SampleOperationName, channel });

            Assert.That(hasClosed && notifiedError == AuthenticationErrorType.ConnectionFailed, Is.True);
        }

        [Test]
        public void ReportFaultAndClose_CommunicationExceptionWithFaultedChannel_AbortsChannelAndNotifiesError()
        {
            ICommunicationObject channel = Substitute.For<ICommunicationObject>();
            channel.State.Returns(CommunicationState.Faulted);
            bool hasAborted = false;
            channel.When(target => target.Abort()).Do(_ => hasAborted = true);
            AuthenticationErrorType? notifiedError = null;
            object handler = CreateFaultHandler(Substitute.For<ILoggerService>(), error => notifiedError = error);

            InvokeMethod(handler, ReportFaultAndCloseMethodName,
                new[] { typeof(CommunicationException), typeof(string), typeof(ICommunicationObject) },
                new object[] { new CommunicationException(FaultMessage), SampleOperationName, channel });

            Assert.That(hasAborted && notifiedError == AuthenticationErrorType.CommunicationError, Is.True);
        }

        [Test]
        public void ReportFaultAndClose_TimeoutExceptionWithOpenedChannel_ClosesChannelAndNotifiesTimeout()
        {
            ICommunicationObject channel = Substitute.For<ICommunicationObject>();
            channel.State.Returns(CommunicationState.Opened);
            bool hasClosed = false;
            channel.When(target => target.Close()).Do(_ => hasClosed = true);
            AuthenticationErrorType? notifiedError = null;
            object handler = CreateFaultHandler(Substitute.For<ILoggerService>(), error => notifiedError = error);

            InvokeMethod(handler, ReportFaultAndCloseMethodName,
                new[] { typeof(TimeoutException), typeof(string), typeof(ICommunicationObject) },
                new object[] { new TimeoutException(FaultMessage), SampleOperationName, channel });

            Assert.That(hasClosed && notifiedError == AuthenticationErrorType.Timeout, Is.True);
        }

        [Test]
        public void ReportFaultAndClose_NullChannel_NotifiesTimeoutWithoutThrowing()
        {
            AuthenticationErrorType? notifiedError = null;
            object handler = CreateFaultHandler(Substitute.For<ILoggerService>(), error => notifiedError = error);

            InvokeMethod(handler, ReportFaultAndCloseMethodName,
                new[] { typeof(TimeoutException), typeof(string), typeof(ICommunicationObject) },
                new object[] { new TimeoutException(FaultMessage), SampleOperationName, null });

            Assert.That(notifiedError, Is.EqualTo(AuthenticationErrorType.Timeout));
        }

        private static object CreateFaultHandler(ILoggerService logger,
            Action<AuthenticationErrorType> connectionErrorNotifier)
        {
            Type handlerType = Assembly.Load(ModelAssemblyName).GetType(WcfFaultHandlerTypeName, true);
            return Activator.CreateInstance(handlerType, logger, connectionErrorNotifier);
        }

        private static void InvokeMethod(object target, string methodName, Type[] parameterTypes, object[] arguments)
        {
            MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.Public,
                null, parameterTypes, null);
            method.Invoke(target, arguments);
        }
    }
}
