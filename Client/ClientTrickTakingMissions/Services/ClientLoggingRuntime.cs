using System.ComponentModel;
using System.Windows;
using System;

using Model.Services;
using TrickTakingMissions.Logging.Abstractions.Ports;
using TrickTakingMissions.Logging.Abstractions;
using ViewModel.Services;
using ViewModel.ViewModels;

namespace View.Services
{
    /// <summary>
    /// Exposes the logger factory configured at the WPF composition root.
    /// </summary>
    internal static class ClientLoggingRuntime
    {
        private const string RuntimeNotInitializedMessage =
            "ClientLoggingRuntime must be initialized during App.OnStartup before creating views.";

        private static readonly object SyncRoot = new object();
        private static readonly DependencyObject DesignModeProbe = new DependencyObject();
        private static ILoggerFactory _loggerFactory;

        public static void Initialize(ILoggerFactory loggerFactory)
        {
            if (loggerFactory == null)
            {
                throw new ArgumentNullException(nameof(loggerFactory));
            }

            lock (SyncRoot)
            {
                _loggerFactory = loggerFactory;
            }
        }

        public static ILoggerService CreateLogger<TCaller>()
        {
            ILoggerService logger = null;
            bool isRuntimeInitialized;
            lock (SyncRoot)
            {
                isRuntimeInitialized = _loggerFactory != null;
                if (isRuntimeInitialized)
                {
                    logger = _loggerFactory.CreateLogger<TCaller>();
                }
            }
            if (!isRuntimeInitialized)
            {
                if (DesignerProperties.GetIsInDesignMode(DesignModeProbe))
                {
                    logger = NullLoggerService.Instance;
                }
                else
                {
                    throw new InvalidOperationException(RuntimeNotInitializedMessage);
                }
            }
            return logger;
        }

        public static AccountCredentialUiServices CreateAccountCredentialServices()
        {
            return new AccountCredentialUiServices
            {
                Client = new AccountCredentialClient(CreateLogger<AccountCredentialClient>()),
                Dialogs = new WpfAccountCredentialDialogs(),
                GetCultureName = () => Properties.Settings.Default.LanguageCode
            };
        }

        public static PlayerProfileCommands CreatePlayerProfileCommands(bool allowsGuestLobbyAccess)
        {
            return new PlayerProfileCommands(new WpfPlayerProfileNavigation(), allowsGuestLobbyAccess);
        }

        public static ViewModelUiServices CreateUiServices<TCaller>(bool allowsGuestLobbyAccess = false)
        {
            return new ViewModelUiServices(
                new WpfNavigationService(),
                new WpfDialogService(),
                CreateLogger<TCaller>())
            {
                PlayerProfiles = CreatePlayerProfileCommands(allowsGuestLobbyAccess)
            };
        }

        public static ViewModelNavigationLogging CreateNavigationLogging<TCaller>()
        {
            return new ViewModelNavigationLogging(
                new WpfNavigationService(),
                CreateLogger<TCaller>())
            {
                PlayerProfiles = CreatePlayerProfileCommands(true)
            };
        }
    }
}
