using System;
using System.IO;
using System.Linq;

using log4net;
using log4net.Appender;
using log4net.Core;
using log4net.Repository.Hierarchy;
using NUnit.Framework;
using TrickTakingMissions.Logging;
using TrickTakingMissions.Logging.Abstractions;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Server.Host.Tests.Logging
{
    [TestFixture]
    public sealed class TestsLoggingAndConfigurator
    {
        private const string LogFileName = "test-logging.log";
        private const string PlaceholderTemplate = "Event {Code} with {Detail}";
        private const string PlainMessage = "Plain log entry";
        private const string CodeValue = "EVT-1";
        private const string ExpectedFormatted = "Event EVT-1 with null";
        private const string SimulatedFailureMessage = "Simulated exception";
        private const string ExpectedRollingAppenderName = "RollingFileAppender";

        private const int ZeroCount = 0;
        private const int SingleCount = 1;
        private const int EightLogEventsCount = 8;

        private string _tempDirectory;

        [SetUp]
        public void SetUp()
        {
            _tempDirectory = Path.Combine(Path.GetTempPath(), "TTM_LogTests_" + Guid.NewGuid().ToString("N"));
            ResetLog4NetRepository();
        }

        [TearDown]
        public void TearDown()
        {
            ResetLog4NetRepository();
            if (Directory.Exists(_tempDirectory))
            {
                Directory.Delete(_tempDirectory, true);
            }
        }

        [Test]
        public void Configure_UnconfiguredRepository_RegistersRollingFileAppenderAndCreatesDirectory()
        {
            Log4NetConfigurator.Configure(_tempDirectory, LogFileName);
            Hierarchy hierarchy = (Hierarchy)LogManager.GetRepository();
            bool configuredProperly = hierarchy.Configured &&
                Directory.Exists(_tempDirectory) &&
                hierarchy.Root.GetAppender(ExpectedRollingAppenderName) != null;

            Assert.That(configuredProperly, Is.True);
        }

        [Test]
        public void ConfigureWithMinimumLevel_AlreadyConfigured_DoesNotDuplicateAppenders()
        {
            Log4NetConfigurator.ConfigureWithMinimumLevel(_tempDirectory, LogFileName, Level.Debug);
            Log4NetConfigurator.ConfigureWithMinimumLevel(_tempDirectory, LogFileName, Level.Warn);
            Hierarchy hierarchy = (Hierarchy)LogManager.GetRepository();

            Assert.That(hierarchy.Root.Appenders.Count, Is.EqualTo(SingleCount));
        }

        [Test]
        public void LoggerFactory_CreateLoggerByTypeAndGeneric_ReturnsLoggerServiceInstances()
        {
            LoggerFactory factory = new LoggerFactory();

            ILoggerService genericLogger = factory.CreateLogger<TestsLoggingAndConfigurator>();
            ILoggerService typedLogger = factory.CreateLogger(typeof(TestsLoggingAndConfigurator));
            bool bothCreated = genericLogger is LoggerService && typedLogger is LoggerService;

            Assert.That(bothCreated, Is.True);
        }

        [Test]
        public void LoggerService_AllSeverityLevelsEnabled_EmitsAllEightEvents()
        {
            MemoryAppender memoryAppender = ConfigureMemoryAppender(Level.All);
            ILoggerService logger = new LoggerFactory().CreateLogger<TestsLoggingAndConfigurator>();
            InvalidOperationException sampleException = new InvalidOperationException(SimulatedFailureMessage);

            logger.Trace(PlainMessage);
            logger.Debug(PlainMessage);
            logger.Information(PlainMessage);
            logger.Warning(PlainMessage);
            logger.Error(PlainMessage);
            logger.Error(sampleException, PlainMessage);
            logger.Fatal(PlainMessage);
            logger.Fatal(sampleException, PlainMessage);

            Assert.That(memoryAppender.GetEvents().Length, Is.EqualTo(EightLogEventsCount));
        }

        [Test]
        public void LoggerService_NamedPlaceholdersWithNullArgument_FormatsExpectedMessage()
        {
            MemoryAppender memoryAppender = ConfigureMemoryAppender(Level.All);
            ILoggerService logger = new LoggerFactory().CreateLogger<TestsLoggingAndConfigurator>();

            logger.Information(PlaceholderTemplate, CodeValue, null);
            LoggingEvent[] events = memoryAppender.GetEvents();
            string rendered = events.Length == SingleCount ? events[ZeroCount].RenderedMessage : string.Empty;

            Assert.That(rendered, Is.EqualTo(ExpectedFormatted));
        }

        [Test]
        public void LoggerService_NullMessageTemplate_EmitsEmptyMessageWithoutThrowing()
        {
            MemoryAppender memoryAppender = ConfigureMemoryAppender(Level.All);
            ILoggerService logger = new LoggerFactory().CreateLogger<TestsLoggingAndConfigurator>();

            logger.Warning(null);
            LoggingEvent[] events = memoryAppender.GetEvents();
            bool emittedEmpty = events.Length == SingleCount && events[ZeroCount].RenderedMessage == string.Empty;

            Assert.That(emittedEmpty, Is.True);
        }

        [Test]
        public void LoggerService_AllLevelsDisabled_EmitsNoEvents()
        {
            MemoryAppender memoryAppender = ConfigureMemoryAppender(Level.Off);
            ILoggerService logger = new LoggerFactory().CreateLogger<TestsLoggingAndConfigurator>();
            InvalidOperationException sampleException = new InvalidOperationException(SimulatedFailureMessage);

            logger.Trace(PlainMessage);
            logger.Debug(PlainMessage);
            logger.Information(PlainMessage);
            logger.Warning(PlainMessage);
            logger.Error(PlainMessage);
            logger.Error(sampleException, PlainMessage);
            logger.Fatal(PlainMessage);
            logger.Fatal(sampleException, PlainMessage);

            Assert.That(memoryAppender.GetEvents().Length, Is.EqualTo(ZeroCount));
        }

        [Test]
        public void NullLoggerService_AllSeverityMethods_CompleteWithoutThrowing()
        {
            ILoggerService logger = NullLoggerService.Instance;
            InvalidOperationException sampleException = new InvalidOperationException(SimulatedFailureMessage);

            logger.Trace(PlainMessage);
            logger.Debug(PlainMessage);
            logger.Information(PlainMessage);
            logger.Warning(PlainMessage);
            logger.Error(PlainMessage);
            logger.Error(sampleException, PlainMessage);
            logger.Fatal(PlainMessage);
            logger.Fatal(sampleException, PlainMessage);

            Assert.That(logger, Is.SameAs(NullLoggerService.Instance));
        }

        private static MemoryAppender ConfigureMemoryAppender(Level minimumLevel)
        {
            Hierarchy hierarchy = (Hierarchy)LogManager.GetRepository();
            hierarchy.ResetConfiguration();
            MemoryAppender appender = new MemoryAppender();
            appender.ActivateOptions();
            hierarchy.Root.AddAppender(appender);
            hierarchy.Root.Level = minimumLevel;
            hierarchy.Configured = true;

            return appender;
        }

        private static void ResetLog4NetRepository()
        {
            Hierarchy hierarchy = (Hierarchy)LogManager.GetRepository();
            foreach (IAppender appender in hierarchy.GetAppenders().ToArray())
            {
                appender.Close();
            }
            hierarchy.ResetConfiguration();
            hierarchy.Configured = false;
        }
    }
}
