using System;
using System.ComponentModel;
using System.Windows;
using TrickTakingMissions.Logging.Abstractions;
using TrickTakingMissions.Logging.Abstractions.Ports;
using ViewModel.Services;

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
            lock (SyncRoot)
            {
                if (_loggerFactory != null)
                {
                    return _loggerFactory.CreateLogger<TCaller>();
                }
            }

            if (DesignerProperties.GetIsInDesignMode(DesignModeProbe))
            {
                return NullLoggerService.Instance;
            }

            throw new InvalidOperationException(RuntimeNotInitializedMessage);
        }

        public static ViewModelUiServices CreateUiServices<TCaller>()
        {
            return new ViewModelUiServices(
                new WpfNavigationService(),
                new WpfDialogService(),
                CreateLogger<TCaller>());
        }

        public static ViewModelNavigationLogging CreateNavigationLogging<TCaller>()
        {
            return new ViewModelNavigationLogging(
                new WpfNavigationService(),
                CreateLogger<TCaller>());
        }
    }
}
