using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Navigation;
using System.Windows.Threading;

using TrickTakingMissions.Logging.Abstractions.Ports;
using View.Composition;
using View.Views;
using ViewModel.Constants;
using ViewModel.Services;

namespace View.Services
{
    /// <summary>
    /// WPF implementation of <see cref="INavigationService"/> utilizing integer view identifiers.
    /// Manages both MainFrame navigation and modal dialog lifecycles cleanly.
    /// </summary>
    public sealed class WpfNavigationService : INavigationService, IAccountExitNavigation
    {
        private const string LogUnrecognizedViewId = "Unrecognized ViewId={ViewId} requested for navigation.";
        private const string LogUnrecognizedDialogId =
            "Unrecognized DialogId={DialogId} requested for modal presentation.";

        private readonly Dictionary<int, Func<Page>> _pageFactories;
        private readonly Dictionary<int, Func<Window>> _dialogFactories;
        private readonly ILoggerService _logger;

        public WpfNavigationService()
            : this(null, null, ClientLoggingRuntime.CreateLogger<WpfNavigationService>())
        {
        }

        public WpfNavigationService(Dictionary<int, Func<Page>> pageFactories,
            Dictionary<int, Func<Window>> dialogFactories, ILoggerService logger)
        {
            _pageFactories = pageFactories;
            _dialogFactories = dialogFactories;
            _logger = logger;
        }

        /// <summary>
        /// Navigates the main application frame to a page identified by its integer constant.
        /// </summary>
        /// <param name="viewId">The integer identifier from <see cref="ViewId"/>.</param>
        public void NavigateTo(int viewId)
        {
            if (_pageFactories == null && ClientCompositionRoot.Current != null)
            {
                ClientCompositionRoot.Current.NavigationService.NavigateTo(viewId);
            }
            else
            {
                Application.Current?.Dispatcher?.Invoke(() => NavigateToCore(viewId));
            }
        }

        /// <summary>
        /// Navigates the main frame back in history, or to the home screen when there is no history.
        /// Never inspects or closes other application windows.
        /// </summary>
        public void GoBack()
        {
            if (_pageFactories == null && ClientCompositionRoot.Current != null)
            {
                ClientCompositionRoot.Current.NavigationService.GoBack();
            }
            else
            {
                Application.Current?.Dispatcher?.Invoke(GoBackCore);
            }
        }

        /// <summary>
        /// Opens a registered dialog window modally identified by its integer constant.
        /// </summary>
        /// <param name="dialogId">The integer identifier from <see cref="ViewId"/>.</param>
        public void ShowDialog(int dialogId)
        {
            if (_dialogFactories == null && ClientCompositionRoot.Current != null)
            {
                ClientCompositionRoot.Current.NavigationService.ShowDialog(dialogId);
            }
            else
            {
                Application.Current?.Dispatcher?.Invoke(() => ShowDialogCore(dialogId));
            }
        }

        public void ReturnHomeAndClearHistory()
        {
            if (_pageFactories == null && ClientCompositionRoot.Current?.NavigationService is
                IAccountExitNavigation accountExitNavigation)
            {
                accountExitNavigation.ReturnHomeAndClearHistory();
            }
            else
            {
                Application.Current?.Dispatcher?.Invoke(ReturnHomeAndClearHistoryCore);
            }
        }

        private void ReturnHomeAndClearHistoryCore()
        {
            MainWindow mainWindow = FindMainWindow();
            if (mainWindow != null)
            {
                mainWindow.MainFrame.Navigated += OnAccountExitNavigated;
                NavigateToCore(ViewId.HomeScreen);
            }
        }

        private static void OnAccountExitNavigated(object sender, NavigationEventArgs e)
        {
            MainWindow mainWindow = FindMainWindow();
            if (mainWindow != null)
            {
                Frame frame = mainWindow.MainFrame;
                frame.Navigated -= OnAccountExitNavigated;
                frame.Dispatcher.BeginInvoke(new Action(() => ClearAccountNavigationHistory(frame)),
                    DispatcherPriority.Loaded);
            }
        }

        private static void ClearAccountNavigationHistory(Frame frame)
        {
            while (frame.CanGoBack)
            {
                frame.RemoveBackEntry();
            }
        }

        private void NavigateToCore(int viewId)
        {
            if (_pageFactories != null && _pageFactories.TryGetValue(viewId, out Func<Page> factory))
            {
                MainWindow mainWindow = FindMainWindow();
                if (mainWindow != null)
                {
                    mainWindow.MainFrame.Navigate(factory());
                }
            }
            else
            {
                _logger.Warning(LogUnrecognizedViewId, viewId);
            }
        }

        private void GoBackCore()
        {
            MainWindow mainWindow = FindMainWindow();
            if (mainWindow != null)
            {
                if (mainWindow.MainFrame.CanGoBack)
                {
                    mainWindow.MainFrame.GoBack();
                }
                else
                {
                    NavigateTo(ViewId.HomeScreen);
                }
            }
        }

        private void ShowDialogCore(int dialogId)
        {
            if (_dialogFactories != null && _dialogFactories.TryGetValue(dialogId, out Func<Window> factory))
            {
                Window dialog = factory();
                Window owner = ResolveDialogOwner(dialog);
                if (owner != null)
                {
                    dialog.Owner = owner;
                }

                dialog.ShowDialog();
            }
            else
            {
                _logger.Warning(LogUnrecognizedDialogId, dialogId);
            }
        }

        private static MainWindow FindMainWindow()
        {
            MainWindow found = null;

            foreach (Window candidate in Application.Current.Windows)
            {
                if (candidate is MainWindow mainWindow)
                {
                    found = mainWindow;
                }
            }

            return found;
        }

        private static Window ResolveDialogOwner(Window dialog)
        {
            Window owner = null;

            foreach (Window candidate in Application.Current.Windows)
            {
                bool isValidOwner = candidate != dialog && candidate.IsVisible && candidate is MainWindow;
                if (isValidOwner)
                {
                    owner = candidate;
                }
            }

            return owner;
        }
    }
}
