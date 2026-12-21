using System;
using System.Configuration;
using System.Globalization;
using System.IO;
using System.Security;
using System.Security.Cryptography;
using System.ServiceModel;
using System.ServiceModel.Security;
using System.Threading;
using System.Windows;
using System.Windows.Markup;

using NUnit.Framework;
using View;
using View.Composition;
using View.Properties.Langs;

namespace Client.View.Tests
{
    [TestFixture]
    [Apartment(ApartmentState.STA)]
    public sealed class TestsClientStartup
    {
        [TestCase("es-MX", "ClientStartup_Window_Title")]
        [TestCase("en-US", "ClientStartup_Window_Title")]
        [TestCase("es-MX", "ClientStartup_Error_Configuration")]
        [TestCase("en-US", "ClientStartup_Error_Configuration")]
        [TestCase("es-MX", "ClientStartup_Error_Storage")]
        [TestCase("en-US", "ClientStartup_Error_Storage")]
        [TestCase("es-MX", "ClientStartup_Error_Security")]
        [TestCase("en-US", "ClientStartup_Error_Security")]
        [TestCase("es-MX", "ClientStartup_Error_Connection")]
        [TestCase("en-US", "ClientStartup_Error_Connection")]
        [TestCase("es-MX", "ClientStartup_Error_Resources")]
        [TestCase("en-US", "ClientStartup_Error_Resources")]
        public void StartupMessage_FailureCategory_HasLocalizedGuidance(string cultureName, string resourceKey)
        {
            CultureInfo culture = CultureInfo.GetCultureInfo(cultureName);

            string message = Resources.ResourceManager.GetString(resourceKey, culture);

            Assert.That(message, Is.Not.Null.And.Not.Empty);
        }

        [TestCase(null, "es-MX")]
        [TestCase("", "es-MX")]
        [TestCase("invalid-culture", "es-MX")]
        [TestCase("fr-FR", "es-MX")]
        [TestCase("es-MX", "es-MX")]
        [TestCase(" EN-us ", "en-US")]
        public void ResolveCulture_StoredSetting_ReturnsSupportedCulture(string storedCode, string expectedCode)
        {
            string languageCode = storedCode;

            string resolvedCode = App.ResolveStartupCultureCode(languageCode);

            Assert.That(resolvedCode, Is.EqualTo(expectedCode));
        }

        [TestCase("net.tcp://localhost:8090/ProfileImageService")]
        [TestCase("net.tcp://10.50.16.35:8090/ProfileImageService")]
        public void ValidateEndpoint_NetTcpAddress_PreservesAddress(string endpointAddress)
        {
            var expectedEndpoint = new Uri(endpointAddress);

            Uri endpoint = App.ValidateProfileImageEndpoint(endpointAddress);

            Assert.That(endpoint, Is.EqualTo(expectedEndpoint));
        }

        [TestCase(null)]
        [TestCase("relative/address")]
        [TestCase("https://localhost:8090/ProfileImageService")]
        [TestCase("net.tcp://user:password@localhost:8090/ProfileImageService")]
        public void ValidateEndpoint_InvalidAddress_RejectsConfiguration(string endpointAddress)
        {
            string configuredAddress = endpointAddress;

            TestDelegate operation = () => App.ValidateProfileImageEndpoint(configuredAddress);

            Assert.Throws<UriFormatException>(operation);
        }

        [Test]
        public void TryStart_InitializationSucceeds_ReturnsSuccess()
        {
            var startup = new ClientStartupCoordinator(InitializeSuccessfully, IgnoreFailure, PreserveResources);

            bool hasStarted = startup.TryStart();

            Assert.That(hasStarted, Is.True);
        }

        [Test]
        public void TryStart_InitializationSucceeds_PreservesResources()
        {
            int releaseCount = 0;
            var startup = new ClientStartupCoordinator(PreserveResources, IgnoreFailure,
                () => releaseCount++);

            startup.TryStart();

            Assert.That(releaseCount, Is.Zero);
        }

        [TestCase(0, "Configuration")]
        [TestCase(1, "Storage")]
        [TestCase(2, "Resources")]
        [TestCase(3, "Storage")]
        [TestCase(4, "Security")]
        [TestCase(5, "Security")]
        [TestCase(6, "Security")]
        [TestCase(7, "Connection")]
        [TestCase(8, "Connection")]
        [TestCase(9, "Configuration")]
        [TestCase(10, "Configuration")]
        [TestCase(11, "Resources")]
        public void TryStart_PredictableFailure_ReportsCategory(int failureNumber,
            string expectedKind)
        {
            ClientStartupFailureKind? reportedKind = null;
            Action initializeClient = CreateFailingInitialization(failureNumber);
            var startup = new ClientStartupCoordinator(initializeClient,
                (failureKind, exceptionType) => reportedKind = failureKind, PreserveResources);

            startup.TryStart();

            Assert.That(reportedKind.ToString(), Is.EqualTo(expectedKind));
        }

        [Test]
        public void TryStart_InitializationFails_ReleasesResourcesOnce()
        {
            int releaseCount = 0;
            var startup = new ClientStartupCoordinator(() => throw new IOException(),
                IgnoreFailure, () => releaseCount++);

            startup.TryStart();

            Assert.That(releaseCount, Is.EqualTo(1));
        }

        [Test]
        public void TryStart_InitializationFails_ReturnsFailure()
        {
            var startup = new ClientStartupCoordinator(() => throw new ConfigurationErrorsException(),
                IgnoreFailure, PreserveResources);

            bool hasStarted = startup.TryStart();

            Assert.That(hasStarted, Is.False);
        }

        [Test]
        public void TryStart_FailureContainsSensitiveDetails_ReportsOnlyExceptionType()
        {
            string reportedType = null;
            var startup = new ClientStartupCoordinator(() => throw new IOException("private-setting-value"),
                (failureKind, exceptionType) => reportedType = exceptionType, PreserveResources);

            startup.TryStart();

            Assert.That(reportedType, Is.EqualTo(nameof(IOException)));
        }

        [Test]
        public void TryStart_SettingsInitializationFails_ReportsConfiguration()
        {
            ClientStartupFailureKind? reportedKind = null;
            var startup = new ClientStartupCoordinator(
                () => throw new TypeInitializationException("Settings", new ConfigurationErrorsException()),
                (failureKind, exceptionType) => reportedKind = failureKind, PreserveResources);

            startup.TryStart();

            Assert.That(reportedKind, Is.EqualTo(ClientStartupFailureKind.Configuration));
        }

        [Test]
        public void TryStart_ProgrammingDefect_PropagatesDefect()
        {
            var startup = new ClientStartupCoordinator(() => throw new InvalidOperationException(),
                IgnoreFailure, PreserveResources);

            TestDelegate operation = () => startup.TryStart();

            Assert.Throws<InvalidOperationException>(operation);
        }

        private static void InitializeSuccessfully()
        {
        }

        private static void IgnoreFailure(ClientStartupFailureKind failureKind, string exceptionType)
        {
        }

        private static void PreserveResources()
        {
        }

        private static Action CreateFailingInitialization(int failureNumber)
        {
            Action initializeClient;
            switch (failureNumber)
            {
                case 0:
                    initializeClient = () => throw new ConfigurationErrorsException();
                    break;
                case 1:
                    initializeClient = () => throw new IOException();
                    break;
                case 2:
                    initializeClient = () => throw new XamlParseException();
                    break;
                case 3:
                    initializeClient = () => throw new UnauthorizedAccessException();
                    break;
                case 4:
                    initializeClient = () => throw new SecurityException();
                    break;
                case 5:
                    initializeClient = () => throw new CryptographicException();
                    break;
                case 6:
                    initializeClient = () => throw new SecurityNegotiationException();
                    break;
                case 7:
                    initializeClient = () => throw new CommunicationException();
                    break;
                case 8:
                    initializeClient = () => throw new TimeoutException();
                    break;
                case 9:
                    initializeClient = () => throw new UriFormatException();
                    break;
                case 10:
                    initializeClient = () => throw new CultureNotFoundException();
                    break;
                default:
                    initializeClient = () => throw new ResourceReferenceKeyNotFoundException();
                    break;
            }
            return initializeClient;
        }
    }
}
