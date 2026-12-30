using System.Linq;
using System.Windows;

namespace View.Services
{
    /// <summary>Shows modal windows owned by the window that is active in the application.</summary>
    internal static class ModalDialogPresenter
    {
        /// <summary>Assigns the active window as owner, or the main window otherwise, and opens the dialog.</summary>
        /// <param name="dialog">The window to present modally.</param>
        public static void ShowWithActiveOwner(Window dialog)
        {
            ShowDialogWithActiveOwner(dialog);
        }

        /// <summary>
        /// Assigns the active loaded window as owner when available, or centers on screen, and opens the dialog.
        /// </summary>
        /// <param name="dialog">The window to present modally.</param>
        /// <returns>The value returned by <see cref="Window.ShowDialog"/>.</returns>
        public static bool? ShowDialogWithActiveOwner(Window dialog)
        {
            Window owner = ResolveOwner(dialog);
            if (owner != null)
            {
                dialog.Owner = owner;
                dialog.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            }
            else
            {
                dialog.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            }

            return dialog.ShowDialog();
        }

        private static Window ResolveOwner(Window dialog)
        {
            Window owner = null;
            Application application = Application.Current;
            if (application != null)
            {
                Window activeWindow = application.Windows.OfType<Window>().FirstOrDefault(
                    window => window != dialog && window.IsActive && window.IsLoaded && window.IsVisible);
                Window mainWindow = application.MainWindow;
                if (activeWindow != null)
                {
                    owner = activeWindow;
                }
                else if (mainWindow != null && mainWindow != dialog && mainWindow.IsLoaded && mainWindow.IsVisible)
                {
                    owner = mainWindow;
                }
            }

            return owner;
        }
    }
}
