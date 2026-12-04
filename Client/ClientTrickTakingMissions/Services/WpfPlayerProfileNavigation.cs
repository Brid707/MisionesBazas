using System.Linq;
using System.Windows;

using View.Composition;
using View.Views;
using ViewModel.Services;

namespace View.Services
{
    /// <summary>Opens a profile window without replacing or unloading the current lobby page.</summary>
    internal sealed class WpfPlayerProfileNavigation : IPlayerProfileNavigation
    {
        public void OpenProfileByUserId(int profileOwnerUserId)
        {
            if (ClientCompositionRoot.Current != null)
            {
                ShowProfileDialog(ClientCompositionRoot.Current.CreatePublicProfileWindowByUserId(profileOwnerUserId));
            }
        }

        public void OpenProfileByUsername(string profileOwnerUsername)
        {
            if (ClientCompositionRoot.Current != null)
            {
                ShowProfileDialog(
                    ClientCompositionRoot.Current.CreatePublicProfileWindowByUsername(profileOwnerUsername));
            }
        }

        private static void ShowProfileDialog(PlayerProfileWindow profileWindow)
        {
            profileWindow.Owner = Application.Current.Windows.OfType<Window>()
                .FirstOrDefault(window => window.IsActive) ?? Application.Current.MainWindow;
            profileWindow.ShowDialog();
        }
    }
}
