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
            dialog.Owner = Application.Current.Windows.OfType<Window>().FirstOrDefault(window => window.IsActive) ??
                Application.Current.MainWindow;
            dialog.ShowDialog();
        }
    }
}
