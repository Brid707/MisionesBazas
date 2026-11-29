using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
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
    public sealed class WpfNavigationService : INavigationService
    {
        private const string LogUnrecognizedViewId = "Unrecognized ViewId={ViewId} requested for navigation.";
        private const string LogUnrecognizedDialogId =
            "Unrecognized DialogId={DialogId} requested for modal presentation.";

        private static readonly Dictionary<int, Func<Page>> PageFactories = new Dictionary<int, Func<Page>>
        {
            { ViewId.HomeScreen, () => new HomeScreenPage() },
            { ViewId.LoginPage, () => new LoginPage() },
            { ViewId.RegisterPage, () => new RegisterPage() },
            { ViewId.GameMenu, () => new GameMenuPage() },
            { ViewId.Lobby, () => new LobbyPage() },
            { ViewId.Profile, () => new ProfilePage() },
            { ViewId.RecoverPassword, () => new RecoverPasswordPage() },
            { ViewId.SendFriendRequest, () => new SendFriendRequestPage() },
            { ViewId.GameMatch, () => new GameMatchPage() }
        };

        private static readonly Dictionary<int, Func<Window>> DialogFactories = new Dictionary<int, Func<Window>>
        {
            { ViewId.ForgotPasswordDialog, () => new ForgotPasswordWindow() },
            { ViewId.ChangePasswordDialog, () => new ChangePasswordWindow() },
            { ViewId.EnterGameCodeDialog, () => new EnterGameCodeWindow() },
            { ViewId.GameSettingsDialog, () => new GameSettingsWindow() },
            { ViewId.HowToPlayDialog, () => new HowToPlayWindow() },
            { ViewId.ManageFriendRequestDialog, () => new ManageFriendRequestWindow() },
            { ViewId.ScoreBoardDialog, () => new ScoreBoardWindow() },
            { ViewId.SelectLanguageDialog, () => new SelectLanguageWindow() }
        };

        private readonly ILoggerService _logger;

        public WpfNavigationService()
            : this(ClientLoggingRuntime.CreateLogger<WpfNavigationService>())
        {
        }

        public WpfNavigationService(ILoggerService logger)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Navigates the main application frame to a page identified by its integer constant.
        /// </summary>
        /// <param name="viewId">The integer identifier from <see cref="ViewId"/>.</param>
        public void NavigateTo(int viewId)
        {
            Application.Current?.Dispatcher?.Invoke(() =>
            {
                if (PageFactories.TryGetValue(viewId, out var factory))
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
            });
        }

        /// <summary>
        /// Navigates the main frame back in history, or to the home screen when there is no history.
        /// Never inspects or closes other application windows.
        /// </summary>
        public void GoBack()
        {
            Application.Current?.Dispatcher?.Invoke(() =>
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
            });
        }

        /// <summary>
        /// Opens a registered dialog window modally identified by its integer constant.
        /// </summary>
        /// <param name="dialogId">The integer identifier from <see cref="ViewId"/>.</param>
        public void ShowDialog(int dialogId)
        {
            Application.Current?.Dispatcher?.Invoke(() =>
            {
                if (DialogFactories.TryGetValue(dialogId, out var factory))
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
            });
        }

        private static MainWindow FindMainWindow()
        {
            MainWindow found = null;

            foreach (Window candidate in Application.Current.Windows)
            {
                if (candidate is MainWindow)
                {
                    found = (MainWindow)candidate;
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
