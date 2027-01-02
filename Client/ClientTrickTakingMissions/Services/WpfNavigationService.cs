using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Navigation;
using System.Windows.Threading;

using TrickTakingMissions.Logging.Abstractions.Ports;
using View.Views;
using ViewModel.Constants;
using ViewModel.Services;

namespace View.Services
{
    /// <summary>
    /// WPF implementation of <see cref="INavigationService"/> utilizing integer view identifiers.
    /// Manages both MainFrame navigation and modal dialog lifecycles cleanly.
    /// </summary>
    public sealed class WpfNavigationService : INavigationService, IAccountExitNavigation, IOwnProfileNavigation
    {
        private const string LogUnrecognizedViewId = "Unrecognized ViewId={ViewId} requested for navigation.";
        private const string LogUnrecognizedDialogId =
            "Unrecognized DialogId={DialogId} requested for modal presentation.";

        private const string PasswordChangeNavigationFailureMessage =
            "Sign-in navigation after password change could not complete.";

        private const string ProfileNavigationFailureMessage = "The application dispatcher is unavailable.";

        private readonly Dictionary<int, Func<Page>> _pageFactories;
        private readonly Dictionary<int, Func<Window>> _dialogFactories;
        private readonly ILoggerService _logger;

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
            if (viewId == ViewId.Profile)
            {
                ProfilePresentationBoundary.Execute(() =>
                {
                    RequireDispatcher().Invoke(() => NavigateToCore(viewId));
                    return true;
                });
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
            Application.Current?.Dispatcher?.Invoke(GoBackCore);
        }

        /// <summary>
        /// Opens a registered dialog window modally identified by its integer constant.
        /// </summary>
        /// <param name="dialogId">The integer identifier from <see cref="ViewId"/>.</param>
        public void ShowDialog(int dialogId)
        {
            Application.Current?.Dispatcher?.Invoke(() => ShowDialogCore(dialogId));
        }

        public void ReturnHomeAndClearHistory()
        {
            Application.Current?.Dispatcher?.Invoke(ReturnHomeAndClearHistoryCore);
        }

        public void ReturnToSignInAndClearHistory()
        {
            AccountCredentialPresentationBoundary.Execute(() =>
            {
                Application application = Application.Current;
                if (application?.Dispatcher == null || application.Dispatcher.HasShutdownStarted)
                {
                    throw new InvalidOperationException(PasswordChangeNavigationFailureMessage);
                }
                application.Dispatcher.Invoke(ReturnToSignInCore);
                return true;
            });
        }

        internal static void NavigateToSignIn(Frame frame, Func<Page> createSignInPage)
        {
            AccountCredentialPresentationBoundary.Execute(() =>
            {
                Page page = createSignInPage();
                if (page == null)
                {
                    throw new InvalidOperationException(PasswordChangeNavigationFailureMessage);
                }
                frame.Navigated += OnAccountExitNavigated;
                bool hasNavigated = false;
                try
                {
                    hasNavigated = frame.Navigate(page);
                    if (!hasNavigated)
                    {
                        throw new InvalidOperationException(PasswordChangeNavigationFailureMessage);
                    }
                }
                finally
                {
                    if (!hasNavigated)
                    {
                        frame.Navigated -= OnAccountExitNavigated;
                    }
                }
                return true;
            });
        }

        private void ReturnToSignInCore()
        {
            MainWindow mainWindow = FindMainWindow();
            if (mainWindow == null || !_pageFactories.TryGetValue(ViewId.LoginPage, out Func<Page> createSignInPage))
            {
                throw new InvalidOperationException(PasswordChangeNavigationFailureMessage);
            }
            NavigateToSignIn(mainWindow.MainFrame, createSignInPage);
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
            Frame frame = sender as Frame;
            if (frame != null)
            {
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
            if (_pageFactories.TryGetValue(viewId, out Func<Page> factory))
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
            if (_dialogFactories.TryGetValue(dialogId, out Func<Window> factory))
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
        public void GoBackFromProfile()
        {
            ProfilePresentationBoundary.Execute(() =>
            {
                RequireDispatcher().Invoke(GoBackCore);
                return true;
            });
        }

        private static Dispatcher RequireDispatcher()
        {
            Dispatcher dispatcher = Application.Current?.Dispatcher;
            if (dispatcher == null || dispatcher.HasShutdownStarted)
            {
                throw new InvalidOperationException(ProfileNavigationFailureMessage);
            }
            return dispatcher;
        }
    }
}
