using System;
using System.Configuration;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Resources;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using Model.Services;
using Model.Session;
using TrickTakingMissions.Logging;
using TrickTakingMissions.Logging.Abstractions.Ports;
using View.Composition;
using View.Properties.Langs;
using View.Services;

namespace View
{
    /// <summary>
    /// Interaction logic for the WPF application entry point.
    /// </summary>
    public partial class App : Application
    {
        private const string ApplicationFolderName = "TrickTakingMissions";
        private const string LogsFolderName = "Logs";
        private const string ClientLogFileName = "ClientTrickTakingMissions.log";
        private const string ProfileImageEndpointSettingKey = "ProfileImageEndpointAddress";
        private const string ClientStartedTemplate = "TrickTakingMissions desktop client started.";
        private const string ClientExitingTemplate =
            "TrickTakingMissions desktop client exiting with code {ExitCode}.";
        private const string DispatcherUnhandledTemplate = "Unhandled UI dispatcher exception occurred.";
        private const string AppDomainUnhandledTemplate =
            "Unhandled AppDomain exception occurred. IsTerminating: {IsTerminating}.";
        private const string UnobservedTaskTemplate = "Unobserved background task exception occurred.";
        private const int StartupFailureExitCode = 1;
        private const string SpanishCultureCode = "es-MX";
        private const string EnglishCultureCode = "en-US";
        private const string InvalidProfileImageEndpointMessage = "The profile image endpoint must use Net.TCP.";
        private const string StartupFailureTemplate =
            "Client startup failed. Category={FailureCategory}; ExceptionType={ExceptionType}.";
        private const string StartupFailureTraceFormat = "Client startup failed. Category={0}; ExceptionType={1}.";
        private const string StartupNoticeUnavailableTraceFormat =
            "Startup notice resources are unavailable. ExceptionType={0}.";
        private const string StartupCultureFallbackTemplate =
            "Unsupported interface culture in startup settings; using {CultureCode}.";

        private ILoggerService _applicationLogger;
        private IProfileImageCache _profileImages;

        protected override void OnExit(ExitEventArgs e)
        {
            _profileImages?.Dispose();

            if (_applicationLogger != null)
            {
                _applicationLogger.Information(ClientExitingTemplate, e.ApplicationExitCode);
            }

            base.OnExit(e);
        }

        /// <summary>
        /// Applies the specified culture code to the current UI threads and resource manager.
        /// </summary>
        /// <param name="languageCode">The culture code (e.g., 'es-MX', 'en-US') to activate.</param>
        public static void ApplyCulture(string languageCode)
        {
            if (!string.IsNullOrEmpty(languageCode))
            {
                var culture = new CultureInfo(languageCode);
                Thread.CurrentThread.CurrentCulture = culture;
                Thread.CurrentThread.CurrentUICulture = culture;
                CultureInfo.DefaultThreadCurrentCulture = culture;
                CultureInfo.DefaultThreadCurrentUICulture = culture;
                View.Properties.Langs.Resources.Culture = culture;
            }
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            var startup = new ClientStartupCoordinator(() => InitializeClient(e), ReportStartupFailure,
                ReleaseStartupResources);
            if (!startup.TryStart())
            {
                Shutdown(StartupFailureExitCode);
            }
        }

        private void InitializeClient(StartupEventArgs startupEventArgs)
        {
            ILoggerFactory loggerFactory = ConfigureClientLogging();
            string languageCode = View.Properties.Settings.Default.LanguageCode;
            string startupCultureCode = ResolveStartupCultureCode(languageCode);
            if (!string.Equals(languageCode, startupCultureCode, StringComparison.OrdinalIgnoreCase))
            {
                _applicationLogger.Warning(StartupCultureFallbackTemplate, startupCultureCode);
            }
            ApplyCulture(startupCultureCode);
            InitializeComponent();
            InitializeProfileImageCache(loggerFactory);

            ClientCompositionRoot compositionRoot = new ClientCompositionRoot(loggerFactory, _profileImages);
            base.OnStartup(startupEventArgs);

            MainWindow = compositionRoot.CreateMainWindow();
            MainWindow.Show();
            _applicationLogger.Information(ClientStartedTemplate);
        }

        internal static string ResolveStartupCultureCode(string languageCode)
        {
            string startupCultureCode = SpanishCultureCode;
            if (string.Equals(languageCode?.Trim(), EnglishCultureCode, StringComparison.OrdinalIgnoreCase))
            {
                startupCultureCode = EnglishCultureCode;
            }
            return startupCultureCode;
        }

        private void ReleaseStartupResources()
        {
            IProfileImageCache profileImages = _profileImages;
            _profileImages = null;
            profileImages?.Dispose();
        }

        private void ReportStartupFailure(ClientStartupFailureKind failureKind, string exceptionTypeName)
        {
            if (_applicationLogger != null)
            {
                _applicationLogger.Fatal(StartupFailureTemplate, failureKind, exceptionTypeName);
            }
            else
            {
                Trace.TraceError(StartupFailureTraceFormat, failureKind, exceptionTypeName);
            }
            try
            {
                MessageBox.Show(ResolveStartupFailureMessage(failureKind),
                    ClientStartupResources.ClientStartup_Window_Title, MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch (MissingManifestResourceException ex)
            {
                Trace.TraceError(StartupNoticeUnavailableTraceFormat, ex.GetType().Name);
            }
            catch (MissingSatelliteAssemblyException ex)
            {
                Trace.TraceError(StartupNoticeUnavailableTraceFormat, ex.GetType().Name);
            }
        }

        private static string ResolveStartupFailureMessage(ClientStartupFailureKind failureKind)
        {
            string message;
            switch (failureKind)
            {
                case ClientStartupFailureKind.Configuration:
                    message = ClientStartupResources.ClientStartup_Error_Configuration;
                    break;
                case ClientStartupFailureKind.Storage:
                    message = ClientStartupResources.ClientStartup_Error_Storage;
                    break;
                case ClientStartupFailureKind.Security:
                    message = ClientStartupResources.ClientStartup_Error_Security;
                    break;
                case ClientStartupFailureKind.Connection:
                    message = ClientStartupResources.ClientStartup_Error_Connection;
                    break;
                default:
                    message = ClientStartupResources.ClientStartup_Error_Resources;
                    break;
            }
            return message;
        }

        private ILoggerFactory ConfigureClientLogging()
        {
            string localAppDataPath = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string logsDirectory = Path.Combine(localAppDataPath, ApplicationFolderName, LogsFolderName);

            Log4NetConfigurator.Configure(logsDirectory, ClientLogFileName);

            ILoggerFactory loggerFactory = new LoggerFactory();
            LobbySession.Current.ConfigureLogging(loggerFactory);
            FriendshipSession.Current.ConfigureLogging(loggerFactory);
            ConfigureSessionClients(loggerFactory);

            _applicationLogger = loggerFactory.CreateLogger<App>();

            DispatcherUnhandledException += OnDispatcherUnhandledException;
            AppDomain.CurrentDomain.UnhandledException += OnCurrentDomainUnhandledException;
            TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;

            return loggerFactory;
        }

        private static void ConfigureSessionClients(ILoggerFactory loggerFactory)
        {
            LobbySession.Current.ConfigureClient(() => CreateLobbyClient(loggerFactory));
            FriendshipSession.Current.ConfigureClients(() => CreateFriendshipClient(loggerFactory),
                () => new FriendsRequestClient(loggerFactory.CreateLogger<FriendsRequestClient>()));
        }

        private static ILobbyClient CreateLobbyClient(ILoggerFactory loggerFactory)
        {
            ILoggerService logger = loggerFactory.CreateLogger<LobbyClient>();
            return new LobbyClient(logger, new LobbyClientDependencyFactory(logger));
        }

        private static IFriendshipClient CreateFriendshipClient(ILoggerFactory loggerFactory)
        {
            ILoggerService logger = loggerFactory.CreateLogger<FriendshipClient>();
            return new FriendshipClient(logger, new FriendshipServiceClientFactory());
        }

        private void InitializeProfileImageCache(ILoggerFactory loggerFactory)
        {
            string configuredEndpoint = ConfigurationManager.AppSettings[ProfileImageEndpointSettingKey];
            string endpointAddress = string.IsNullOrWhiteSpace(configuredEndpoint)
                ? ServerEndpointConfig.BuildServiceAddress(ServerEndpointConfig.ProfileImageServicePath)
                : configuredEndpoint;
            Uri profileImageEndpoint = ValidateProfileImageEndpoint(endpointAddress);
            ProfileImageClient profileImageClient = new ProfileImageClient(profileImageEndpoint.AbsoluteUri,
                loggerFactory.CreateLogger<ProfileImageClient>());
            ProfileImageCache profileImageCache = new ProfileImageCache(profileImageClient,
                loggerFactory.CreateLogger<ProfileImageCache>());
            _profileImages = profileImageCache;
            profileImageCache.ObserveAccountAvailability(FriendshipSession.Current);
        }

        internal static Uri ValidateProfileImageEndpoint(string endpointAddress)
        {
            Uri endpoint;
            if (!Uri.TryCreate(endpointAddress, UriKind.Absolute, out endpoint) ||
                endpoint.Scheme != Uri.UriSchemeNetTcp || string.IsNullOrWhiteSpace(endpoint.Host) ||
                !string.IsNullOrEmpty(endpoint.UserInfo))
            {
                throw new UriFormatException(InvalidProfileImageEndpointMessage);
            }
            return endpoint;
        }

        private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            _applicationLogger.Fatal(e.Exception, DispatcherUnhandledTemplate);
        }

        private void OnCurrentDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            Exception unhandledException = e.ExceptionObject as Exception;
            _applicationLogger.Fatal(unhandledException, AppDomainUnhandledTemplate, e.IsTerminating);
        }

        private void OnUnobservedTaskException(object sender, UnobservedTaskExceptionEventArgs e)
        {
            _applicationLogger.Error(e.Exception, UnobservedTaskTemplate);
            e.SetObserved();
        }
    }
}
