using System;
using System.Globalization;
using System.Reflection;
using System.Threading;

using NSubstitute;
using NUnit.Framework;
using TestSupport;
using TrickTakingMissions.Logging.Abstractions;
using TrickTakingMissions.Logging.Abstractions.Ports;
using View.Properties.Langs;
using View.Services;
using ViewModel.Services;

namespace Client.View.Tests.Account
{
    [TestFixture]
    [NonParallelizable]
    [Apartment(ApartmentState.STA)]
    public sealed class TestsCredentialResourcesAndLoggingRuntime
    {
        private const string SpanishCultureName = "es-MX";
        private const string EnglishCultureName = "en-US";

        private const string LoggerFactoryFieldName = "_loggerFactory";

        private CultureInfo _originalCulture;
        private ILoggerFactory _originalLoggerFactory;

        [SetUp]
        public void SetUp()
        {
            _originalCulture = Resources.Culture;
            FieldInfo factoryField = typeof(ClientLoggingRuntime).GetField(LoggerFactoryFieldName,
                BindingFlags.NonPublic | BindingFlags.Static);
            _originalLoggerFactory = (ILoggerFactory)factoryField.GetValue(null);
        }

        [TearDown]
        public void TearDown()
        {
            Resources.Culture = _originalCulture;
            ClientLoggingRuntime.Initialize(_originalLoggerFactory);
        }

        [TestCase(SpanishCultureName)]
        [TestCase(EnglishCultureName)]
        public void CredentialResources_AllProperties_ReturnNonEmptyLocalizedStrings(string cultureName)
        {
            Resources.Culture = CultureInfo.GetCultureInfo(cultureName);
            PropertyInfo[] properties = typeof(CredentialResources).GetProperties(
                BindingFlags.Public | BindingFlags.Static);
            bool hasLocalizedValues = properties.Length > 0;
            foreach (PropertyInfo property in properties)
            {
                string value = (string)property.GetValue(null);
                if (string.IsNullOrWhiteSpace(value))
                {
                    hasLocalizedValues = false;
                }
            }

            Assert.That(hasLocalizedValues, Is.True);
        }

        [Test]
        public void ClientLoggingRuntime_CreateLoggerWithoutInitialization_ThrowsInvalidOperationException()
        {
            ClientLoggingRuntime.Initialize(null);

            InvalidOperationException failure = ExceptionCapture.Capture<InvalidOperationException>(
                () => ClientLoggingRuntime.CreateLogger<TestsCredentialResourcesAndLoggingRuntime>());

            Assert.That(failure, Is.Not.Null);
        }

        [Test]
        public void ClientLoggingRuntime_CreateLoggerAfterInitialization_ReturnsFactoryLogger()
        {
            ILoggerFactory factory = CreateStubLoggerFactory();
            ClientLoggingRuntime.Initialize(factory);

            ILoggerService logger = ClientLoggingRuntime.CreateLogger<TestsCredentialResourcesAndLoggingRuntime>();

            Assert.That(logger, Is.SameAs(NullLoggerService.Instance));
        }

        [Test]
        public void ClientLoggingRuntime_CreateAccountCredentialServices_ReturnsConfiguredServices()
        {
            ClientLoggingRuntime.Initialize(CreateStubLoggerFactory());

            AccountCredentialUiServices services = ClientLoggingRuntime.CreateAccountCredentialServices();
            bool isPopulated = services != null &&
                services.Client != null &&
                services.Dialogs != null &&
                services.UserSession != null &&
                services.GetCultureName != null;

            Assert.That(isPopulated, Is.True);
        }

        [Test]
        public void ClientLoggingRuntime_CreateUiServices_ReturnsConfiguredUiServices()
        {
            ClientLoggingRuntime.Initialize(CreateStubLoggerFactory());

            ViewModelUiServices services =
                ClientLoggingRuntime.CreateUiServices<TestsCredentialResourcesAndLoggingRuntime>(true);
            bool isPopulated = services != null &&
                services.NavigationService != null &&
                services.DialogService != null &&
                services.Logger != null &&
                services.PlayerProfiles != null;

            Assert.That(isPopulated, Is.True);
        }

        [Test]
        public void ClientLoggingRuntime_CreateNavigationLogging_ReturnsConfiguredNavigationLogging()
        {
            ClientLoggingRuntime.Initialize(CreateStubLoggerFactory());

            ViewModelNavigationLogging services =
                ClientLoggingRuntime.CreateNavigationLogging<TestsCredentialResourcesAndLoggingRuntime>();
            bool isPopulated = services != null &&
                services.NavigationService != null &&
                services.Logger != null &&
                services.PlayerProfiles != null;

            Assert.That(isPopulated, Is.True);
        }

        private static ILoggerFactory CreateStubLoggerFactory()
        {
            ILoggerFactory factory = Substitute.For<ILoggerFactory>();
            factory.CreateLogger<TestsCredentialResourcesAndLoggingRuntime>().Returns(NullLoggerService.Instance);
            factory.CreateLogger<Model.Services.AccountCredentialClient>().Returns(NullLoggerService.Instance);
            factory.CreateLogger<WpfDialogService>().Returns(NullLoggerService.Instance);
            factory.CreateLogger<Model.Services.PlayerProfileClient>().Returns(NullLoggerService.Instance);

            return factory;
        }
    }
}
