using System;
using System.ComponentModel;
using System.Windows;
using Model.Services;
using Model.Session;
using TrickTakingMissions.Logging.Abstractions;
using TrickTakingMissions.Logging.Abstractions.Ports;
using ViewModel.Models;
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
                UserSession = UserSession.Current,
                GetCultureName = () => Properties.Settings.Default.LanguageCode
            };
        }

        public static IPlayerProfileClient CreatePlayerProfileClient()
        {
            return new PlayerProfileClient(CreateLogger<PlayerProfileClient>(), new PlayerProfileChannelFactory());
        }

        public static PlayerProfileCommands CreatePlayerProfileCommands(bool canGuestsAccessLobby)
        {
            return new PlayerProfileCommands(new PlayerProfileCommandDependencies
            {
                ProfileNavigation = new WpfPlayerProfileNavigation(),
                DialogService = new WpfDialogService(CreateLogger<WpfDialogService>()),
                ProfileClient = CreatePlayerProfileClient(),
                UserSession = UserSession.Current,
                LobbySession = LobbySession.Current,
                AccountAvailability = FriendshipSession.Current,
                CanGuestsAccessLobby = canGuestsAccessLobby
            });
        }

        public static ViewModelUiServices CreateUiServices<TCaller>(bool canGuestsAccessLobby = false)
        {
            return new ViewModelUiServices(
                new WpfNavigationService(),
                new WpfDialogService(),
                CreateLogger<TCaller>())
            {
                UserSession = UserSession.Current,
                PlayerProfiles = CreatePlayerProfileCommands(canGuestsAccessLobby)
            };
        }

        public static ViewModelNavigationLogging CreateNavigationLogging<TCaller>()
        {
            return new ViewModelNavigationLogging(
                new WpfNavigationService(),
                CreateLogger<TCaller>())
            {
                UserSession = UserSession.Current,
                PlayerProfiles = CreatePlayerProfileCommands(true)
            };
        }
    }
}
